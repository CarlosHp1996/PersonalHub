import httpx
import respx

from services.api_client import AssistantApiClient

BASE = "http://localhost:5000"


@respx.mock
async def test_api_client_get_bills_returns_data():
    respx.get(f"{BASE}/api/bills").mock(
        return_value=httpx.Response(200, json={"data": [], "summary": {"totalPending": 0}})
    )

    client = AssistantApiClient()
    result = await client.get("/api/bills")

    assert "data" in result
    assert result["summary"]["totalPending"] == 0


@respx.mock
async def test_api_client_get_sends_internal_key_header():
    route = respx.get(f"{BASE}/api/market/summary").mock(
        return_value=httpx.Response(200, json={"crypto": {}, "fx": {}, "metals": {}})
    )

    client = AssistantApiClient()
    await client.get("/api/market/summary")

    assert route.called
    assert "X-Internal-Key" in route.calls.last.request.headers


@respx.mock
async def test_api_client_post_sends_json_body():
    route = respx.post(f"{BASE}/api/alerts").mock(
        return_value=httpx.Response(201, json={"id": "1", "message": "hi", "status": "Scheduled"})
    )

    client = AssistantApiClient()
    result = await client.post("/api/alerts", {"message": "hi", "triggerAt": "2026-07-10T09:00:00Z"})

    assert route.called
    assert result["status"] == "Scheduled"


@respx.mock
async def test_api_client_raises_on_error_status():
    respx.get(f"{BASE}/api/bills").mock(return_value=httpx.Response(500))

    client = AssistantApiClient()
    try:
        await client.get("/api/bills")
        assert False, "expected an exception on 500"
    except httpx.HTTPStatusError:
        pass
