# bot/formatters/report_formatter.py
from datetime import datetime

from bot.formatters.bill_formatter import escape_markdown
from bot.formatters.market_formatter import format_market
from bot.formatters.polymarket_formatter import format_portfolio as format_polymarket_portfolio
from bot.formatters.weather_formatter import format_weather


def _ok(value) -> bool:
    """True when a section's data arrived successfully (not None, not an exception)."""
    return value is not None and not isinstance(value, BaseException)


def _fmt_brl(value: float) -> str:
    return f"{value:,.2f}".replace(",", "X").replace(".", ",").replace("X", ".")


def _bills_section(bills) -> str:
    if not _ok(bills) or not isinstance(bills, dict):
        return "💸 *Contas*\n_Indisponível_"
    summary = bills.get("summary", {}) or {}
    pending = summary.get("totalPending", 0)
    overdue = summary.get("totalOverdue", 0)
    total = escape_markdown(_fmt_brl(summary.get("totalAmountDue", 0.0)))
    return (
        "💸 *Contas*\n"
        f"{overdue} atrasada\\(s\\) \\| {pending} pendente\\(s\\)\n"
        f"Total a pagar: R$ {total}"
    )


def _news_section(news) -> str:
    if not _ok(news) or not news:
        return "📰 *Notícias*\n_Indisponível_"
    lines = ["📰 *Notícias*"]
    for article in news:
        title = escape_markdown(article.get("title", ""))
        source = escape_markdown(article.get("source", ""))
        lines.append(f"• {title} \\({source}\\)")
    return "\n".join(lines)


def build_report(market, bills, weather, news, polymarket=None, now: datetime | None = None) -> str:
    """
    Builds the full morning-report message (MarkdownV2). Each argument may be a
    dict (success), None, or an Exception (from asyncio.gather return_exceptions);
    every section degrades to "Indisponível" instead of failing the whole report.
    `polymarket` additionally degrades to "Indisponível" on its own when the
    tracker has no Polymarket credentials configured (see polymarket_formatter).
    """
    now = now or datetime.now()
    date_str = escape_markdown(now.strftime("%d/%m/%Y"))

    parts = [
        f"☀️ *Bom dia\\!* — {date_str}",
        "",
        format_market(market) if _ok(market) else "📊 *Mercados*\n_Indisponível_",
        "",
        _bills_section(bills),
        "",
        format_weather(weather) if _ok(weather) else "🌤️ *Clima*\n_Indisponível_",
        "",
        format_polymarket_portfolio(polymarket) if _ok(polymarket) else "🎯 *Polymarket*\n_Indisponível_",
        "",
        _news_section(news),
        "",
        "_Gerado automaticamente às 07:00 BRT_",
    ]
    return "\n".join(parts)
