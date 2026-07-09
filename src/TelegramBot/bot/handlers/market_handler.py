# bot/handlers/market_handler.py
import logging

from telegram import Update
from telegram.ext import ContextTypes

from bot.formatters.market_formatter import format_crypto, format_fx, format_market
from services.api_client import api_client

logger = logging.getLogger(__name__)


async def market_summary(update: Update, context: ContextTypes.DEFAULT_TYPE):
    try:
        data = await api_client.get("/api/market/summary")
        await update.message.reply_text(format_market(data), parse_mode="MarkdownV2")
    except Exception as e:
        logger.exception("Failed to fetch market summary")
        await update.message.reply_text(f"❌ Não foi possível buscar os mercados: {str(e)}")


async def crypto(update: Update, context: ContextTypes.DEFAULT_TYPE):
    try:
        data = await api_client.get("/api/market/crypto")
        await update.message.reply_text(format_crypto(data), parse_mode="MarkdownV2")
    except Exception as e:
        logger.exception("Failed to fetch crypto prices")
        await update.message.reply_text(f"❌ Não foi possível buscar as criptomoedas: {str(e)}")


async def dollar(update: Update, context: ContextTypes.DEFAULT_TYPE):
    try:
        data = await api_client.get("/api/market/fx")
        await update.message.reply_text(format_fx(data), parse_mode="MarkdownV2")
    except Exception as e:
        logger.exception("Failed to fetch FX rates")
        await update.message.reply_text(f"❌ Não foi possível buscar o câmbio: {str(e)}")
