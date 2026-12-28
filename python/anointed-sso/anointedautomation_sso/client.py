# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
"""Sign in with Anointed Automation: a server-side OpenID Connect client.

Authorization code + PKCE S256, state and nonce, RS256 ID token verification via JWKS, refresh, revoke,
userinfo, logout URL and back-channel logout token validation. SERVER ONLY: it holds the client secret.

The flow secrets (state, nonce, PKCE verifier and an optional validated return target) ride ONE
short-lived httpOnly cookie between the start and callback requests, so no server session store is needed.
"""

from __future__ import annotations

import json
import threading
import time
from dataclasses import dataclass, field
from typing import Any, Callable, Dict, List, Mapping, Optional, Tuple
from urllib.parse import parse_qsl, urlencode, urljoin, urlsplit, urlunsplit

from . import jwt_verify
from ._util import (
    b64url_to_json,
    is_object,
    json_to_b64url,
    random_b64url,
    serialize_cookie,
    sha256_b64url,
    string_or_none,
    timing_safe_equal,
)
from .errors import AnointedSsoError
from .http import HttpResponse, HttpTransport, urllib_transport
from .return_to import create_return_to_validator, is_loopback_host, safe_relative_path

#: The production issuer. Pass it explicitly as ``issuer``.
ANOINTED_ISSUER = "https://api.anointedautomation.net/"

#: Default scope. ``profile`` is left out on purpose: it makes the consent screen ask users without a
#: username to pick one first. Add it only when the app needs a name.
DEFAULT_SCOPE = "openid email"

#: Default oldest ``iat`` (seconds) accepted on a back-channel Logout Token.
LOGOUT_MAX_AGE_SECONDS = 300

#: Minimum seconds between forced JWKS refetches (unknown ``kid``), so bad tokens cannot flood the issuer.
JWKS_REFETCH_COOLDOWN_SECONDS = 60

#: The member a back-channel Logout Token's ``events`` claim must carry.
BACKCHANNEL_LOGOUT_EVENT = "http://schemas.openid.net/event/backchannel-logout"

_RESERVED_AUTHORIZE_PARAMS = frozenset(
    ["client_id", "redirect_uri", "response_type", "scope", "state", "nonce", "code_challenge", "code_challenge_method"]
)


def safe_return_to(value: object) -> Optional[str]:
    """Keep a return target only when it is a same-site path (blocks open redirects)."""
    return safe_relative_path(value)


@dataclass(frozen=True)
class AnointedUser:
    """The app-facing user from validated ID token claims."""

    sub: str
    email: Optional[str]
    email_verified: bool
    name: Optional[str]
    preferred_username: Optional[str]
    given_name: Optional[str]
    family_name: Optional[str]
    picture: Optional[str]
    sid: Optional[str]


@dataclass(frozen=True)
class AnointedTokens:
    access_token: Optional[str]
    id_token: Optional[str]
    refresh_token: Optional[str]
    token_type: Optional[str]
    scope: Optional[str]
    expires_at: Optional[float]


@dataclass(frozen=True)
class AuthorizeRequest:
    """Where to send the browser, and the flow cookie to set on that response."""

    url: str
    state: str
    redirect_uri: str
    cookie_name: str
    cookie_value: str
    cookie_options: Dict[str, Any]
    set_cookie_header: str


@dataclass(frozen=True)
class SignInResult:
    user: AnointedUser
    claims: Dict[str, Any]
    tokens: AnointedTokens
    return_to: Optional[str]


@dataclass(frozen=True)
class LogoutToken:
    """A validated back-channel Logout Token."""

    sub: Optional[str]
    sid: Optional[str]
    jti: str
    exp: Optional[float]
    claims: Dict[str, Any] = field(repr=False)


@dataclass(frozen=True)
class ClientOptions:
    """Every optional setting of :class:`AnointedClient`, so its constructor stays short.

    A plain ``ClientOptions()`` gives the same defaults the former keyword arguments had.

    :param allowed_redirect_uris: When set, every redirect URI must be exactly one of these.
    :param allowed_return_origins: Origins an absolute ``return_to`` may point at.
    :param is_allowed_return_to: Custom approval for an absolute ``return_to`` (still https only).
    :param scope: Space separated; must include ``openid``. Default ``openid email``.
    :param require_verified_email: Default True when the scope includes ``email``.
    :param cookie_name: Name of the short-lived flow cookie.
    :param cookie_path: Path of the flow cookie; must start with ``/``.
    :param cookie_domain: Domain of the flow cookie; None keeps it host only.
    :param flow_ttl_seconds: How long a started sign-in may take.
    :param clock_skew_seconds: Allowed clock difference for token times.
    :param metadata_ttl_seconds: How long discovery and JWKS stay cached.
    :param http_timeout_seconds: Timeout of every issuer request.
    :param http: Injectable transport (tests, proxies). Default: standard library.
    :param now: Clock in seconds since the epoch (tests).
    """

    allowed_redirect_uris: Optional[List[str]] = None
    allowed_return_origins: Optional[List[str]] = None
    is_allowed_return_to: Optional[Callable[[str], bool]] = None
    scope: str = DEFAULT_SCOPE
    require_verified_email: Optional[bool] = None
    cookie_name: str = "aa_sso_flow"
    cookie_path: str = "/"
    cookie_domain: Optional[str] = None
    flow_ttl_seconds: float = 600
    clock_skew_seconds: float = 60
    metadata_ttl_seconds: float = 3600
    http_timeout_seconds: float = 10
    http: Optional[HttpTransport] = None
    now: Optional[Callable[[], float]] = None


def _require_string(value: Any, name: str) -> str:
    if not isinstance(value, str) or value.strip() == "":
        raise AnointedSsoError("config", f"{name} is required")
    return value


def _parse_secure_url(value: Any, label: str, code: str) -> Tuple[str, Any]:
    try:
        parts = urlsplit(str(value))
        _ = parts.port
    except ValueError as err:
        raise AnointedSsoError(code, f"{label} is not an absolute URL") from err
    if parts.scheme == "" or parts.netloc == "":
        raise AnointedSsoError(code, f"{label} is not an absolute URL")
    if parts.scheme != "https" and not (parts.scheme == "http" and is_loopback_host(parts.hostname)):
        raise AnointedSsoError(code, f"{label} must use https (http is allowed only for localhost)")
    if parts.fragment != "":
        raise AnointedSsoError(code, f"{label} must not contain a fragment")
    return str(value), parts


def _positive(value: Any, name: str) -> float:
    if isinstance(value, bool) or not isinstance(value, (int, float)) or value <= 0:
        raise AnointedSsoError("config", f"{name} must be a positive number")
    return value


def _check_redirect_uri(value: Any, allowed: Optional[frozenset], code: str) -> Tuple[str, Any]:
    if not isinstance(value, str) or value.strip() == "":
        raise AnointedSsoError(code, "redirect_uri must be a non-empty string")
    uri, parts = _parse_secure_url(value, "redirect_uri", code)
    if allowed is not None and uri not in allowed:
        raise AnointedSsoError(code, f"redirect_uri {uri} is not in allowed_redirect_uris")
    return uri, parts


def _check_client_secret(value: Any) -> Optional[str]:
    if value is None:
        return None
    if not isinstance(value, str) or value.strip() == "":
        raise AnointedSsoError("config", "client_secret must be a non-empty string when given")
    return value


def _check_allowed_redirect_uris(value: Any) -> Optional[frozenset]:
    if value is None:
        return None
    if not isinstance(value, (list, tuple)) or len(value) == 0:
        raise AnointedSsoError("config", "allowed_redirect_uris must be a non-empty list")
    for entry in value:
        _check_redirect_uri(entry, None, "config")
    return frozenset(value)


def _resolve_redirect_setting(redirect_uri: Any, allowed: Optional[frozenset]) -> Tuple[Optional[Callable[[Any], Any]], Optional[Tuple[str, Any]]]:
    if callable(redirect_uri):
        return redirect_uri, None
    return None, _check_redirect_uri(_require_string(redirect_uri, "redirect_uri"), allowed, "config")


def _check_scope(scope: Any) -> List[str]:
    if not isinstance(scope, str):
        raise AnointedSsoError("config", "scope must be a string")
    scopes = [s for s in scope.split(" ") if s != ""]
    if "openid" not in scopes:
        raise AnointedSsoError("config", "scope must include openid")
    return scopes


def _check_cookie_name(value: Any) -> str:
    if not isinstance(value, str) or value == "":
        raise AnointedSsoError("config", "cookie_name must be a string")
    return value


def _check_cookie_path(value: Any) -> None:
    if not isinstance(value, str) or not value.startswith("/"):
        raise AnointedSsoError("config", "cookie_path must start with /")


def _check_cookie_domain(value: Any) -> None:
    if value is not None and (not isinstance(value, str) or value == ""):
        raise AnointedSsoError("config", "cookie_domain must be a non-empty string")


def _check_require_verified_email(value: Any, scopes: List[str]) -> bool:
    if value is not None and not isinstance(value, bool):
        raise AnointedSsoError("config", "require_verified_email must be a boolean")
    return "email" in scopes if value is None else value


def _check_callable(value: Any, name: str, default: Callable[..., Any]) -> Callable[..., Any]:
    if value is None:
        return default
    if not callable(value):
        raise AnointedSsoError("config", f"{name} must be callable")
    return value


def _build_cookie_options(options: ClientOptions, flow_ttl: float, *, secure: bool) -> Dict[str, Any]:
    cookie_options: Dict[str, Any] = {
        "path": options.cookie_path,
        "max_age": flow_ttl,
        "http_only": True,
        "secure": secure,
        "same_site": "Lax",
        "domain": options.cookie_domain,
    }
    try:
        serialize_cookie(options.cookie_name, "", cookie_options)
    except ValueError as err:
        raise AnointedSsoError("config", f"cookie_name {options.cookie_name} is not a valid cookie name") from err
    return cookie_options


def _is_number(value: Any) -> bool:
    return isinstance(value, (int, float)) and not isinstance(value, bool)


def _require_logout_header(header: Dict[str, Any]) -> None:
    if header.get("typ") != "logout+jwt":
        raise ValueError("typ is not logout+jwt")


def _require_logout_issuer(payload: Dict[str, Any], issuer: str) -> None:
    if payload.get("iss") != issuer:
        raise ValueError(f"iss {payload.get('iss')} does not match {issuer}")


def _require_logout_iat(payload: Dict[str, Any], *, now: float, skew: float, max_age_seconds: float) -> None:
    iat = payload.get("iat")
    if not _is_number(iat):
        raise ValueError("iat is missing")
    if iat - skew > now:
        raise ValueError("token was issued in the future")
    if now - iat > max_age_seconds + skew:
        raise ValueError("token is too old")


def _require_logout_exp(payload: Dict[str, Any], *, now: float, skew: float) -> None:
    if "exp" not in payload:
        return
    exp = payload.get("exp")
    if not _is_number(exp) or now > exp + skew:
        raise ValueError("token is expired")


def _require_logout_event(payload: Dict[str, Any]) -> None:
    events = payload.get("events")
    if not is_object(events) or not is_object(events.get(BACKCHANNEL_LOGOUT_EVENT)):
        raise ValueError("events does not carry the back-channel logout event")


def _require_logout_nonce(payload: Dict[str, Any]) -> None:
    if "nonce" in payload:
        raise ValueError("a logout token must not carry a nonce")


def _require_logout_jti(payload: Dict[str, Any]) -> str:
    jti = payload.get("jti")
    if not isinstance(jti, str) or jti == "":
        raise ValueError("jti is missing")
    return jti


def _require_logout_subjects(payload: Dict[str, Any]) -> Tuple[Optional[str], Optional[str]]:
    sub = string_or_none(payload.get("sub"))
    sid = string_or_none(payload.get("sid"))
    if sub is None and sid is None:
        raise ValueError("neither sub nor sid is present")
    return sub, sid


def _validate_logout_claims(
    payload: Dict[str, Any],
    *,
    issuer: str,
    client_id: str,
    now: float,
    skew: float,
    max_age_seconds: float,
) -> LogoutToken:
    _require_logout_issuer(payload, issuer)
    jwt_verify.assert_audience(payload, client_id)
    _require_logout_iat(payload, now=now, skew=skew, max_age_seconds=max_age_seconds)
    _require_logout_exp(payload, now=now, skew=skew)
    _require_logout_event(payload)
    _require_logout_nonce(payload)
    jti = _require_logout_jti(payload)
    sub, sid = _require_logout_subjects(payload)
    exp = payload.get("exp") if "exp" in payload else None
    return LogoutToken(sub, sid, jti, exp, payload)


def _flow_cookie_body(value: Any) -> Optional[Dict[str, Any]]:
    """The decoded flow cookie object, or None when the value is absent or not base64url JSON."""
    if not isinstance(value, str) or value == "":
        return None
    try:
        body = b64url_to_json(value)
    except (ValueError, UnicodeDecodeError):
        return None
    return body if is_object(body) else None


def _flow_cookie_fields(body: Dict[str, Any]) -> Optional[Tuple[str, str, str, float]]:
    """``(state, nonce, verifier, created_at)`` from the flow cookie, or None when a field is wrong."""
    state, nonce, verifier, created_at = body.get("s"), body.get("n"), body.get("v"), body.get("t")
    if not (isinstance(state, str) and isinstance(nonce, str) and isinstance(verifier, str)):
        return None
    if isinstance(created_at, bool) or not isinstance(created_at, (int, float)):
        return None
    if state == "" or nonce == "" or verifier == "":
        return None
    return state, nonce, verifier, created_at


def _callback_params(uri: str, url: Optional[str], query: Any) -> Dict[str, str]:
    """The callback parameters from a callback URL or a query mapping/pairs."""
    if isinstance(url, str):
        return dict(parse_qsl(urlsplit(urljoin(uri, url)).query, keep_blank_values=True))
    if query is not None:
        items = query.items() if hasattr(query, "items") else query
        return {k: v for k, v in items if isinstance(k, str) and isinstance(v, str)}
    raise AnointedSsoError("config", "handle_callback needs url or query")


def _require_flow_state(params: Dict[str, str], flow: Dict[str, Any], *, issuer: str, now: float, flow_ttl: float) -> None:
    """Reject a callback whose state, age or ``iss`` does not match the flow."""
    if not timing_safe_equal(params.get("state"), flow["state"]):
        raise AnointedSsoError("state_mismatch", "state does not match the flow cookie")
    if now - flow["created_at"] > flow_ttl:
        raise AnointedSsoError("flow_expired", "the sign-in flow expired")
    iss = params.get("iss")
    if iss is not None and iss != issuer:
        raise AnointedSsoError("issuer_mismatch", f"callback iss {iss} does not match {issuer}")


def _require_callback_code(params: Dict[str, str]) -> str:
    """The authorization code, after raising any provider ``error`` first."""
    error = params.get("error")
    if error is not None:
        description = params.get("error_description")
        message = error if description is None else f"{error}: {description}"
        raise AnointedSsoError("access_denied" if error == "access_denied" else "provider_error", message, oauth_error=error)
    code = params.get("code")
    if code is None or code == "":
        raise AnointedSsoError("missing_code", "the callback has no code")
    return code


def _post_partner_password(http: HttpTransport, url: str, body: bytes, timeout: float) -> Optional[HttpResponse]:
    """POST the partner-password request; None on 404 (no password for this sub)."""
    try:
        response = http("POST", url, {"content-type": "application/json", "accept": "application/json"}, body, timeout)
    except OSError as err:
        raise AnointedSsoError("http", f"{url} request failed: {err}") from err
    if response.status == 404:
        return None
    if not response.ok:
        raise AnointedSsoError("http", f"{url} -> {response.status}", status=response.status)
    return response


def _password_from_envelope(response: HttpResponse, url: str) -> str:
    """The one-time password inside a partner-password response envelope."""
    try:
        envelope = json.loads(response.body)
    except ValueError as err:
        raise AnointedSsoError("http", f"{url} returned invalid JSON") from err
    data = envelope.get("Data") if is_object(envelope) else None
    password = data.get("Password") if is_object(data) else None
    if not isinstance(password, str) or password == "":
        raise AnointedSsoError("http", f"{url} response has no password")
    return password


class AnointedClient:
    """A "Sign in with Anointed Automation" client.

    Configuration is validated immediately (fail fast). Discovery and JWKS are fetched lazily and cached
    for ``metadata_ttl_seconds``; the JWKS is refetched once when a token names an unknown ``kid``.

    :param issuer: ``ANOINTED_ISSUER`` (pass it explicitly).
    :param client_id: ``aa_<your key id>``.
    :param redirect_uri: The exact registered callback URL, or a callable taking the framework request and
        returning it (one client can then serve several hosts). Every value must be https.
    :param client_secret: Server only. Not needed to start a sign-in; required by the code exchange,
        refresh, revoke and ``take_new_user_password``.
    :param options: A :class:`ClientOptions` with every other setting; ``None`` uses the documented
        defaults. ``options.http`` and ``options.now`` accept a transport and a clock (tests, proxies).
    """

    def __init__(
        self,
        *,
        issuer: str,
        client_id: str,
        redirect_uri: Any,
        client_secret: Optional[str] = None,
        options: Optional[ClientOptions] = None,
    ) -> None:
        settings = ClientOptions() if options is None else options
        if not isinstance(settings, ClientOptions):
            raise AnointedSsoError("config", "options must be a ClientOptions")
        self.issuer = _require_string(issuer, "issuer")
        _parse_secure_url(self.issuer, "issuer", "config")
        self.client_id = _require_string(client_id, "client_id")
        self._client_secret = _check_client_secret(client_secret)

        self._allowed_redirect_uris: Optional[frozenset] = _check_allowed_redirect_uris(settings.allowed_redirect_uris)
        self._redirect_resolver: Optional[Callable[[Any], Any]] = None
        self._static_redirect: Optional[Tuple[str, Any]] = None
        self._redirect_resolver, self._static_redirect = _resolve_redirect_setting(redirect_uri, self._allowed_redirect_uris)
        self.redirect_uri: Optional[str] = None if self._static_redirect is None else self._static_redirect[0]

        self.validate_return_to = create_return_to_validator(settings.allowed_return_origins, settings.is_allowed_return_to)

        self._scopes = _check_scope(settings.scope)
        self.scope = " ".join(self._scopes)
        self.cookie_name = _check_cookie_name(settings.cookie_name)
        _check_cookie_path(settings.cookie_path)
        _check_cookie_domain(settings.cookie_domain)
        self._flow_ttl = _positive(settings.flow_ttl_seconds, "flow_ttl_seconds")
        self._skew = _positive(settings.clock_skew_seconds, "clock_skew_seconds")
        self._metadata_ttl = _positive(settings.metadata_ttl_seconds, "metadata_ttl_seconds")
        self._http_timeout = _positive(settings.http_timeout_seconds, "http_timeout_seconds")
        self._require_verified_email = _check_require_verified_email(settings.require_verified_email, self._scopes)
        self._http: HttpTransport = _check_callable(settings.http, "http", urllib_transport)
        self._clock: Callable[[], float] = _check_callable(settings.now, "now", time.time)

        secure = True if self._static_redirect is None else self._static_redirect[1].scheme == "https"
        self._cookie_options = _build_cookie_options(settings, self._flow_ttl, secure=secure)

        self._lock = threading.Lock()
        self._discovery: Optional[Tuple[Dict[str, Any], float]] = None
        self._jwks: Optional[Tuple[Dict[str, Any], float]] = None
        self._jwks_forced_at: Optional[float] = None

    # ---- internals -------------------------------------------------------------------------------

    def _request_json(
        self,
        method: str,
        url: str,
        fail_code: str,
        *,
        headers: Optional[Dict[str, str]] = None,
        data: Optional[bytes] = None,
    ) -> Any:
        try:
            response: HttpResponse = self._http(method, url, headers or {"accept": "application/json"}, data, self._http_timeout)
        except OSError as err:
            raise AnointedSsoError(fail_code, f"{url} request failed: {err}") from err
        body: Any = None
        if response.body != "":
            try:
                body = json.loads(response.body)
            except ValueError:
                body = None
        if not response.ok:
            oauth_error = body.get("error") if is_object(body) and isinstance(body.get("error"), str) else None
            detail = "" if oauth_error is None else f" {oauth_error}"
            raise AnointedSsoError(fail_code, f"{url} -> {response.status}{detail}", status=response.status, oauth_error=oauth_error)
        return body

    def _post_form(self, url: str, fields: Dict[str, str], fail_code: str) -> Any:
        if self._client_secret is None:
            raise AnointedSsoError("config", "client_secret is required to call the token endpoint (confidential client)")
        payload = dict(fields)
        payload["client_id"] = self.client_id
        payload["client_secret"] = self._client_secret
        return self._request_json(
            "POST",
            url,
            fail_code,
            headers={"content-type": "application/x-www-form-urlencoded", "accept": "application/json"},
            data=urlencode(payload).encode("utf-8"),
        )

    def discover(self, *, force: bool = False) -> Dict[str, Any]:
        """The issuer's discovery document (cached)."""
        with self._lock:
            if not force and self._discovery is not None and self._discovery[1] > self._clock():
                return self._discovery[0]
            url = f"{self.issuer.rstrip('/')}/.well-known/openid-configuration"
            doc = self._request_json("GET", url, "discovery")
            if not is_object(doc):
                raise AnointedSsoError("discovery", "discovery document is not a JSON object")
            if doc.get("issuer") != self.issuer:
                raise AnointedSsoError("discovery", f"discovery issuer {doc.get('issuer')} does not match {self.issuer}")
            for key in ("authorization_endpoint", "token_endpoint", "jwks_uri"):
                if not isinstance(doc.get(key), str):
                    raise AnointedSsoError("discovery", f"discovery document has no {key}")
                _parse_secure_url(doc[key], key, "discovery")
            methods = doc.get("code_challenge_methods_supported")
            if isinstance(methods, list) and "S256" not in methods:
                raise AnointedSsoError("discovery", "provider does not advertise PKCE S256")
            self._discovery = (doc, self._clock() + self._metadata_ttl)
            return doc

    def get_jwks(self, *, force: bool = False) -> Dict[str, Any]:
        """The issuer's JWKS (cached).

        A forced refetch (unknown ``kid``) runs at most once per ``JWKS_REFETCH_COOLDOWN_SECONDS``; inside the
        cooldown the cached JWKS is returned.
        """
        doc = self.discover()
        with self._lock:
            now = self._clock()
            if not force and self._jwks is not None and self._jwks[1] > now:
                return self._jwks[0]
            if force:
                if (
                    self._jwks is not None
                    and self._jwks_forced_at is not None
                    and now - self._jwks_forced_at < JWKS_REFETCH_COOLDOWN_SECONDS
                ):
                    return self._jwks[0]
                self._jwks_forced_at = now
            jwks = self._request_json("GET", doc["jwks_uri"], "http")
            if not is_object(jwks) or not isinstance(jwks.get("keys"), list):
                raise AnointedSsoError("http", "JWKS has no keys array")
            self._jwks = (jwks, self._clock() + self._metadata_ttl)
            return jwks

    def _verify_with_jwks(self, token: str) -> Tuple[Dict[str, Any], Dict[str, Any]]:
        try:
            return jwt_verify.verify_rs256(token, self.get_jwks())
        except jwt_verify.UnknownKidError:
            return jwt_verify.verify_rs256(token, self.get_jwks(force=True))

    def _validate_id_token(self, id_token: str, nonce: Optional[str]) -> Dict[str, Any]:
        try:
            _, payload = self._verify_with_jwks(id_token)
            jwt_verify.validate_id_token_claims(
                payload,
                issuer=self.issuer,
                client_id=self.client_id,
                nonce=nonce,
                now=self._clock(),
                clock_skew_seconds=self._skew,
            )
            return payload
        except AnointedSsoError:
            raise
        except (ValueError, jwt_verify.UnknownKidError) as err:
            raise AnointedSsoError("id_token_invalid", f"id_token rejected: {err}") from err

    def _user_from_claims(self, claims: Dict[str, Any]) -> AnointedUser:
        verified = claims.get("email_verified") is True
        raw_email = claims.get("email")
        email = raw_email.strip().lower() if verified and isinstance(raw_email, str) and raw_email.strip() != "" else None
        if self._require_verified_email and email is None:
            raise AnointedSsoError("email_not_verified", "the ID token carries no verified email")
        return AnointedUser(
            sub=claims["sub"],
            email=email,
            email_verified=email is not None,
            name=string_or_none(claims.get("name")),
            preferred_username=string_or_none(claims.get("preferred_username")),
            given_name=string_or_none(claims.get("given_name")),
            family_name=string_or_none(claims.get("family_name")),
            picture=string_or_none(claims.get("picture")),
            sid=string_or_none(claims.get("sid")),
        )

    def _normalize_tokens(self, raw: Dict[str, Any]) -> AnointedTokens:
        expires_in = raw.get("expires_in")
        numeric = isinstance(expires_in, (int, float)) and not isinstance(expires_in, bool)
        return AnointedTokens(
            access_token=string_or_none(raw.get("access_token")),
            id_token=string_or_none(raw.get("id_token")),
            refresh_token=string_or_none(raw.get("refresh_token")),
            token_type=string_or_none(raw.get("token_type")),
            scope=string_or_none(raw.get("scope")),
            expires_at=self._clock() + expires_in if numeric else None,
        )

    def _resolve_redirect(self, redirect_uri: Optional[str], request: Any) -> Tuple[str, Any]:
        if redirect_uri is not None:
            return _check_redirect_uri(redirect_uri, self._allowed_redirect_uris, "redirect_uri_rejected")
        if self._redirect_resolver is not None:
            try:
                value = self._redirect_resolver(request)
            except Exception as err:  # noqa: BLE001 - any resolver failure is a rejection
                raise AnointedSsoError("redirect_uri_rejected", "the redirect_uri function raised") from err
            return _check_redirect_uri(value, self._allowed_redirect_uris, "redirect_uri_rejected")
        assert self._static_redirect is not None
        return self._static_redirect

    def resolve_redirect_uri(self, request: Any = None) -> str:
        """The redirect URI the client would use for a request (validated)."""
        return self._resolve_redirect(None, request)[0]

    def decode_flow_cookie(self, value: Any) -> Optional[Dict[str, Any]]:
        """Decode the flow cookie value; None when absent or malformed."""
        body = _flow_cookie_body(value)
        if body is None:
            return None
        fields = _flow_cookie_fields(body)
        if fields is None:
            return None
        state, nonce, verifier, created_at = fields
        return {"state": state, "nonce": nonce, "verifier": verifier, "created_at": created_at, "return_to": self.validate_return_to(body.get("r"))}

    # ---- public flow -----------------------------------------------------------------------------

    def create_authorize_request(
        self,
        *,
        return_to: Optional[str] = None,
        prompt: Optional[str] = None,
        login_hint: Optional[str] = None,
        extra_params: Optional[Mapping[str, str]] = None,
        redirect_uri: Optional[str] = None,
        request: Any = None,
    ) -> AuthorizeRequest:
        """Start a sign-in: the authorize URL plus the flow cookie to set on the redirect response."""
        uri, parts = self._resolve_redirect(redirect_uri, request)
        doc = self.discover()
        state = random_b64url(32)
        nonce = random_b64url(32)
        verifier = random_b64url(48)
        params: List[Tuple[str, str]] = [
            ("client_id", self.client_id),
            ("redirect_uri", uri),
            ("response_type", "code"),
            ("scope", self.scope),
            ("state", state),
            ("nonce", nonce),
            ("code_challenge", sha256_b64url(verifier)),
            ("code_challenge_method", "S256"),
        ]
        if prompt is not None:
            params.append(("prompt", str(prompt)))
        if login_hint is not None:
            params.append(("login_hint", str(login_hint)))
        if extra_params is not None:
            for key, value in extra_params.items():
                if key in _RESERVED_AUTHORIZE_PARAMS:
                    raise AnointedSsoError("config", f"extra_params may not set {key}")
                params.append((key, str(value)))
        base = urlsplit(doc["authorization_endpoint"])
        query = "&".join(filter(None, [base.query, urlencode(params)]))
        url = urlunsplit((base.scheme, base.netloc, base.path, query, ""))

        flow: Dict[str, Any] = {"s": state, "n": nonce, "v": verifier, "t": int(self._clock())}
        safe = self.validate_return_to(return_to)
        if safe is not None:
            flow["r"] = safe
        value = json_to_b64url(flow)
        options = dict(self._cookie_options)
        options["secure"] = parts.scheme == "https"
        return AuthorizeRequest(
            url=url,
            state=state,
            redirect_uri=uri,
            cookie_name=self.cookie_name,
            cookie_value=value,
            cookie_options=options,
            set_cookie_header=serialize_cookie(self.cookie_name, value, options),
        )

    def handle_callback(
        self,
        *,
        query: Any = None,
        url: Optional[str] = None,
        cookie_value: Optional[str] = None,
        redirect_uri: Optional[str] = None,
        request: Any = None,
    ) -> SignInResult:
        """Finish a sign-in on the callback request.

        In order: the flow cookie must exist; ``state`` must match it (constant time) before anything else;
        the flow must not be older than ``flow_ttl_seconds``; ``iss``, when sent, must be our issuer
        (RFC 9207); a provider ``error`` is raised; the code is exchanged with the secret and PKCE
        verifier; the ID token is verified (RS256 via JWKS, iss, aud/azp, exp/iat, nonce, sub) and a
        verified email enforced when required. Always clear the flow cookie afterwards.

        :param query: The callback query as a mapping (``str -> str``) or ``(k, v)`` pairs, instead of ``url``.
        """
        uri, _ = self._resolve_redirect(redirect_uri, request)
        params = _callback_params(uri, url, query)
        flow = self.decode_flow_cookie(cookie_value)
        if flow is None:
            raise AnointedSsoError("flow_missing", "the sign-in flow cookie is missing or malformed")
        _require_flow_state(params, flow, issuer=self.issuer, now=self._clock(), flow_ttl=self._flow_ttl)
        code = _require_callback_code(params)

        doc = self.discover()
        raw = self._post_form(
            doc["token_endpoint"],
            {"grant_type": "authorization_code", "code": code, "redirect_uri": uri, "code_verifier": flow["verifier"]},
            "token_exchange",
        )
        claims = self._exchange_claims(raw, flow["nonce"])
        return SignInResult(self._user_from_claims(claims), claims, self._normalize_tokens(raw), flow["return_to"])

    def _exchange_claims(self, raw: Any, nonce: Optional[str]) -> Dict[str, Any]:
        """The verified ID token claims from a token endpoint response."""
        if not is_object(raw) or not isinstance(raw.get("id_token"), str):
            raise AnointedSsoError("token_exchange", "the token response has no id_token")
        return self._validate_id_token(raw["id_token"], nonce)

    def refresh(self, refresh_token: str, *, expected_sub: Optional[str] = None) -> Tuple[AnointedTokens, Optional[Dict[str, Any]]]:
        """Refresh tokens (needs ``offline_access``). Each refresh returns a NEW refresh token.

        ``invalid_grant`` (code ``token_exchange``, ``oauth_error="invalid_grant"``) means the user
        disconnected the app, was suspended, or the app was disabled: treat it as signed out.
        """
        if not isinstance(refresh_token, str) or refresh_token == "":
            raise AnointedSsoError("config", "refresh_token is required")
        doc = self.discover()
        raw = self._post_form(doc["token_endpoint"], {"grant_type": "refresh_token", "refresh_token": refresh_token}, "token_exchange")
        if not is_object(raw):
            raise AnointedSsoError("token_exchange", "the token response is not a JSON object")
        claims = None
        if isinstance(raw.get("id_token"), str):
            claims = self._validate_id_token(raw["id_token"], None)
            if expected_sub is not None and claims["sub"] != expected_sub:
                raise AnointedSsoError("id_token_invalid", "refreshed id_token names a different sub")
        return self._normalize_tokens(raw), claims

    def revoke(self, token: str, *, token_type_hint: str = "refresh_token") -> None:
        """Revoke a token (RFC 7009). Call it with the refresh token when the user signs out."""
        if not isinstance(token, str) or token == "":
            raise AnointedSsoError("config", "token is required")
        doc = self.discover()
        if not isinstance(doc.get("revocation_endpoint"), str):
            raise AnointedSsoError("discovery", "provider has no revocation_endpoint")
        self._post_form(doc["revocation_endpoint"], {"token": token, "token_type_hint": token_type_hint}, "http")

    def fetch_user_info(self, access_token: str) -> Dict[str, Any]:
        """Call UserInfo with an access token."""
        if not isinstance(access_token, str) or access_token == "":
            raise AnointedSsoError("config", "access_token is required")
        doc = self.discover()
        if not isinstance(doc.get("userinfo_endpoint"), str):
            raise AnointedSsoError("discovery", "provider has no userinfo_endpoint")
        info = self._request_json(
            "GET", doc["userinfo_endpoint"], "http", headers={"authorization": f"Bearer {access_token}", "accept": "application/json"}
        )
        if not is_object(info) or not isinstance(info.get("sub"), str):
            raise AnointedSsoError("http", "userinfo response has no sub")
        return info

    def take_new_user_password(self, sub: str) -> Optional[str]:
        """The password generated for a NEW user's account on your site (server only).

        Call it right after ``handle_callback`` when you create the local account, hash it with your own
        hasher and store the hash. It can be taken exactly once and expires about 15 minutes after consent.
        Returns None for a returning user (or when already taken or expired). Needs ``client_secret``.
        """
        if not isinstance(sub, str) or sub == "":
            raise AnointedSsoError("config", "sub is required")
        if self._client_secret is None:
            raise AnointedSsoError("config", "client_secret is required to take a new user's password (server only)")
        url = f"{self.issuer.rstrip('/')}/api/oauth/partner-password"
        body = json.dumps({"clientId": self.client_id, "clientSecret": self._client_secret, "subject": sub}).encode("utf-8")
        response = _post_partner_password(self._http, url, body, self._http_timeout)
        return None if response is None else _password_from_envelope(response, url)

    def build_logout_url(
        self,
        *,
        id_token_hint: Optional[str] = None,
        post_logout_redirect_uri: Optional[str] = None,
        state: Optional[str] = None,
    ) -> str:
        """The provider logout (end session) URL to send the browser to."""
        doc = self.discover()
        if not isinstance(doc.get("end_session_endpoint"), str):
            raise AnointedSsoError("discovery", "provider has no end_session_endpoint")
        params: List[Tuple[str, str]] = [("client_id", self.client_id)]
        if id_token_hint is not None:
            params.append(("id_token_hint", id_token_hint))
        if post_logout_redirect_uri is not None:
            _parse_secure_url(post_logout_redirect_uri, "post_logout_redirect_uri", "config")
            params.append(("post_logout_redirect_uri", post_logout_redirect_uri))
        if state is not None:
            params.append(("state", state))
        base = urlsplit(doc["end_session_endpoint"])
        query = "&".join(filter(None, [base.query, urlencode(params)]))
        return urlunsplit((base.scheme, base.netloc, base.path, query, ""))

    def verify_logout_token(self, logout_token: str, *, max_age_seconds: float = LOGOUT_MAX_AGE_SECONDS) -> LogoutToken:
        """Validate a back-channel Logout Token (OpenID Connect Back-Channel Logout 1.0).

        Checks RS256 signature via JWKS, header ``typ: logout+jwt``, iss, aud/azp, iat recent and not in
        the future, exp (when present), the back-channel logout event, no ``nonce``, a ``jti``, and ``sub``
        and/or ``sid``. Replay protection is separate: see ``handle_backchannel_logout``.

        :raises AnointedSsoError: ``logout_token_invalid`` (answer 400) or ``http`` when the JWKS cannot be
            read (answer 5xx).
        """
        try:
            header, payload = self._verify_with_jwks(logout_token)
            _require_logout_header(header)
            return _validate_logout_claims(
                payload,
                issuer=self.issuer,
                client_id=self.client_id,
                now=self._clock(),
                skew=self._skew,
                max_age_seconds=max_age_seconds,
            )
        except AnointedSsoError:
            raise
        except (ValueError, jwt_verify.UnknownKidError) as err:
            raise AnointedSsoError("logout_token_invalid", f"logout token rejected: {err}") from err

    @property
    def clock_skew_seconds(self) -> float:
        return self._skew

    def now(self) -> float:
        return self._clock()

    def clear_flow_cookie_options(self) -> Dict[str, Any]:
        """Cookie options (Max-Age 0) that clear the flow cookie."""
        options = dict(self._cookie_options)
        options["max_age"] = 0
        return options

    def clear_flow_cookie_header(self) -> str:
        """``Set-Cookie`` header value that clears the flow cookie."""
        options = dict(self._cookie_options)
        options["max_age"] = 0
        return serialize_cookie(self.cookie_name, "", options)
