# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
"""Set the flow cookie on a framework response; Django, Flask and Starlette share it."""

from __future__ import annotations

from typing import Any, Mapping, Optional


def set_flow_cookie(response: Any, cookie_name: str, value: str, options: Mapping[str, Any], samesite: Optional[str] = None) -> None:
    """Set the flow cookie on a response that has ``set_cookie``.

    :param response: A Django ``HttpResponse``, a Flask response or a Starlette ``Response``.
    :param options: The client's cookie options (``max_age``, ``path``, ``domain``, ``secure``,
        ``http_only`` and ``same_site``).
    :param samesite: Overrides ``options['same_site']`` for a framework that spells the value in
        lower case (Starlette).
    """
    response.set_cookie(
        cookie_name,
        value,
        max_age=int(options["max_age"]),
        path=options["path"],
        domain=options["domain"],
        secure=options["secure"],
        httponly=options["http_only"],
        samesite=options["same_site"] if samesite is None else samesite,
    )
