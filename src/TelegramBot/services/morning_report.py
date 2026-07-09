# services/morning_report.py
import asyncio
import logging

from bot.formatters.report_formatter import build_report
from services.api_client import api_client
from services.news_digest import get_top_news

logger = logging.getLogger(__name__)


async def generate_and_send(bot, chat_id: int):
    """
    Gathers market, bills, weather and news concurrently and sends the morning
    report to `chat_id`. `return_exceptions=True` means one failing source does
    not abort the whole report.
    """
    try:
        market, bills, weather, polymarket, news = await asyncio.gather(
            api_client.get("/api/market/summary"),
            api_client.get("/api/bills", params={"status": "pending"}),
            api_client.get("/api/weather/current"),
            api_client.get("/api/polymarket/portfolio"),
            get_top_news(),
            return_exceptions=True,
        )
        message = build_report(market, bills, weather, news, polymarket)
        await bot.send_message(chat_id=chat_id, text=message, parse_mode="MarkdownV2")
        logger.info("Morning report sent to chat %s", chat_id)
    except Exception as e:
        logger.exception("Morning report failed")
        await bot.send_message(chat_id=chat_id, text=f"⚠️ Erro ao gerar o relatório matinal: {e}")
