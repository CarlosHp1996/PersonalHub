# bot/handlers/reminder_handler.py
import logging
import re
from datetime import datetime, timezone

from dateparser.search import search_dates
from telegram import Update
from telegram.ext import ContextTypes

from services.api_client import api_client

logger = logging.getLogger(__name__)

# Converts Portuguese hour notation ("9h", "20h30") to "9:00" / "20:30" so
# dateparser reads the time correctly.
_TIME_RE = re.compile(r"(\d{1,2})h(\d{2})?")


def _normalize_times(text: str) -> str:
    return _TIME_RE.sub(lambda m: f"{m.group(1)}:{m.group(2) or '00'}", text)


def parse_reminder(text: str) -> tuple[datetime | None, str]:
    """
    Extracts a datetime from natural-language text and returns
    (trigger_datetime, message). Returns (None, text) when no date is found.
    """
    normalized = _normalize_times(text)
    results = search_dates(
        normalized,
        languages=["pt", "en"],
        settings={"PREFER_DATES_FROM": "future"},
    )
    if not results:
        return None, text

    matched_text, trigger = results[0]
    message = normalized.replace(matched_text, "", 1).strip() or text
    return trigger, message


async def create_reminder(update: Update, context: ContextTypes.DEFAULT_TYPE):
    if not context.args:
        await update.message.reply_text(
            "Uso: `/reminder amanhã 9h reunião com o time`", parse_mode="Markdown"
        )
        return

    text = " ".join(context.args)
    trigger, message = parse_reminder(text)
    if trigger is None:
        await update.message.reply_text(
            "❌ Não consegui entender a data. Ex: `/reminder amanhã 9h dentista`",
            parse_mode="Markdown",
        )
        return

    # Normalize to UTC for the API (naive datetimes are assumed to be local time).
    trigger_utc = trigger.astimezone(timezone.utc)

    try:
        await api_client.post(
            "/api/alerts",
            {"message": message, "triggerAt": trigger_utc.isoformat()},
        )
        # Plain text (no markdown) to avoid escaping the date punctuation.
        await update.message.reply_text(
            f"✅ Lembrete agendado para {trigger.strftime('%d/%m/%Y %H:%M')}: {message}"
        )
    except Exception as e:
        logger.exception("Failed to create reminder")
        await update.message.reply_text(f"❌ Erro ao criar lembrete: {str(e)}")
