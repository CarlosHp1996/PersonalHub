# bot/handlers/report_handler.py
import logging

from telegram import Update
from telegram.ext import ContextTypes

from services.morning_report import generate_and_send

logger = logging.getLogger(__name__)


async def send_report(update: Update, context: ContextTypes.DEFAULT_TYPE):
    """/report — triggers the morning report immediately (for testing / on demand)."""
    await update.message.reply_text("⏳ Gerando o relatório matinal...")
    await generate_and_send(context.bot, update.effective_chat.id)
