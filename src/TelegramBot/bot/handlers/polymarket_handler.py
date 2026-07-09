# bot/handlers/polymarket_handler.py
import logging

from telegram import Update
from telegram.ext import ContextTypes

from bot.formatters.polymarket_formatter import (
    format_pnl,
    format_portfolio,
    format_positions,
    format_trades,
)
from services.api_client import api_client

logger = logging.getLogger(__name__)


async def portfolio_summary(update: Update, context: ContextTypes.DEFAULT_TYPE):
    try:
        data = await api_client.get("/api/polymarket/portfolio")
        await update.message.reply_text(format_portfolio(data), parse_mode="MarkdownV2")
    except Exception as e:
        logger.exception("Failed to fetch Polymarket portfolio")
        await update.message.reply_text(f"❌ Não foi possível buscar o portfólio: {str(e)}")


async def pnl_summary(update: Update, context: ContextTypes.DEFAULT_TYPE):
    try:
        data = await api_client.get("/api/polymarket/portfolio")
        await update.message.reply_text(format_pnl(data), parse_mode="MarkdownV2")
    except Exception as e:
        logger.exception("Failed to fetch Polymarket PnL")
        await update.message.reply_text(f"❌ Não foi possível buscar o PnL: {str(e)}")


async def list_positions(update: Update, context: ContextTypes.DEFAULT_TYPE):
    try:
        data = await api_client.get("/api/polymarket/positions")
        await update.message.reply_text(format_positions(data), parse_mode="MarkdownV2")
    except Exception as e:
        logger.exception("Failed to fetch Polymarket positions")
        await update.message.reply_text(f"❌ Não foi possível buscar as posições: {str(e)}")


async def recent_trades(update: Update, context: ContextTypes.DEFAULT_TYPE):
    try:
        data = await api_client.get("/api/polymarket/trades")
        await update.message.reply_text(format_trades(data), parse_mode="MarkdownV2")
    except Exception as e:
        logger.exception("Failed to fetch Polymarket trades")
        await update.message.reply_text(f"❌ Não foi possível buscar as negociações: {str(e)}")
