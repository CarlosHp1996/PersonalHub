# bot/handlers/weather_handler.py
import logging

from telegram import Update
from telegram.ext import ContextTypes

from bot.formatters.weather_formatter import format_weather
from services.api_client import api_client

logger = logging.getLogger(__name__)


async def current_weather(update: Update, context: ContextTypes.DEFAULT_TYPE):
    try:
        data = await api_client.get("/api/weather/current")
        await update.message.reply_text(format_weather(data), parse_mode="MarkdownV2")
    except Exception as e:
        logger.exception("Failed to fetch weather")
        await update.message.reply_text(f"❌ Não foi possível buscar o clima: {str(e)}")
