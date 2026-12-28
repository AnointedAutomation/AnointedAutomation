# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
"""The shared flow-cookie helper that the Django, Flask and FastAPI adapters use."""

from __future__ import annotations

from typing import Any, Dict

from anointedautomation_sso.adapters._cookie import set_flow_cookie

OPTIONS: Dict[str, Any] = {
    "max_age": 600,
    "path": "/auth",
    "domain": "app.example",
    "secure": True,
    "http_only": True,
    "same_site": "Lax",
}


class RecordingResponse:
    """A stand-in for a framework response that records the ``set_cookie`` call."""

    def __init__(self) -> None:
        self.calls = []

    def set_cookie(self, name: str, value: str, **kwargs: Any) -> None:
        self.calls.append((name, value, kwargs))


def test_set_flow_cookie_maps_every_option():
    """Assumption: each cookie option reaches ``set_cookie`` under its framework name and integer Max-Age."""
    response = RecordingResponse()
    set_flow_cookie(response, "aa_sso_flow", "v", OPTIONS)
    assert response.calls == [
        (
            "aa_sso_flow",
            "v",
            {"max_age": 600, "path": "/auth", "domain": "app.example", "secure": True, "httponly": True, "samesite": "Lax"},
        )
    ]


def test_set_flow_cookie_takes_a_samesite_override():
    """Assumption: the override changes only the SameSite spelling, so Starlette gets its lower case value."""
    response = RecordingResponse()
    set_flow_cookie(response, "aa_sso_flow", "v", OPTIONS, samesite=OPTIONS["same_site"].lower())
    assert response.calls[0][2]["samesite"] == "lax"
    assert response.calls[0][2]["max_age"] == 600 and response.calls[0][2]["path"] == "/auth"
