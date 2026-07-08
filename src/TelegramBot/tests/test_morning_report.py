from unittest.mock import AsyncMock, patch
import services.morning_report as mr

MARKET = {"crypto": {}, "fx": {}, "metals": {}}
BILLS = {"data": [], "summary": {"totalPending": 0, "totalOverdue": 0, "totalAmountDue": 0.0}}
WEATHER = {"city": "Londrina", "temperatureC": 25, "condition": "Céu limpo", "humidity": 50, "windSpeedKmh": 10}


async def test_generate_and_send_sends_message_when_all_services_succeed():
    bot = AsyncMock()
    with patch.object(mr.api_client, "get", new=AsyncMock(side_effect=[MARKET, BILLS, WEATHER])), \
         patch.object(mr, "get_top_news", new=AsyncMock(return_value=[{"title": "T", "source": "S"}])):
        await mr.generate_and_send(bot, 123)

    bot.send_message.assert_awaited_once()
    kwargs = bot.send_message.await_args.kwargs
    assert kwargs["chat_id"] == 123
    assert kwargs["parse_mode"] == "MarkdownV2"


async def test_generate_and_send_still_sends_when_one_service_fails():
    bot = AsyncMock()
    # First gathered call (market) raises; the report must still be sent.
    with patch.object(mr.api_client, "get", new=AsyncMock(side_effect=[Exception("market down"), BILLS, WEATHER])), \
         patch.object(mr, "get_top_news", new=AsyncMock(return_value=[])):
        await mr.generate_and_send(bot, 123)

    bot.send_message.assert_awaited_once()
    sent_text = bot.send_message.await_args.kwargs["text"]
    assert "Indisponível" in sent_text   # market section degraded gracefully
