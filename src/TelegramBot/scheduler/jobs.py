# scheduler/jobs.py
import logging

from apscheduler.schedulers.asyncio import AsyncIOScheduler
from apscheduler.triggers.cron import CronTrigger

from config import settings
from services.morning_report import generate_and_send

logger = logging.getLogger(__name__)


def setup_scheduler(bot) -> AsyncIOScheduler:
    """Configures the APScheduler with the daily morning report at 07:00 BRT."""
    scheduler = AsyncIOScheduler(timezone="America/Sao_Paulo")
    scheduler.add_job(
        generate_and_send,
        trigger=CronTrigger(hour=7, minute=0),
        args=[bot, settings.TELEGRAM_CHAT_ID],
        id="morning_report",
        name="Daily Morning Report",
        replace_existing=True,
    )
    logger.info("Scheduler configured: morning report at 07:00 America/Sao_Paulo")
    return scheduler
