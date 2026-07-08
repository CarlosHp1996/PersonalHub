# bot/formatters/market_formatter.py
from bot.formatters.bill_formatter import escape_markdown


def _fmt_brl(value: float) -> str:
    """Formats a number as Brazilian currency: 1234567.8 -> '1.234.567,80'."""
    return f"{value:,.2f}".replace(",", "X").replace(".", ",").replace("X", ".")


def _arrow(change: float) -> str:
    if change > 0:
        return "🔼"
    if change < 0:
        return "🔽"
    return "➡️"


def _quote_line(label: str, quote: dict | None) -> str:
    """Builds a single MarkdownV2-safe line for a price quote."""
    label_e = escape_markdown(label)
    if not quote:
        return f"{label_e}: _indisponível_"

    price = escape_markdown(_fmt_brl(quote.get("price", 0.0)))
    change = quote.get("changePct24h", 0.0)
    arrow = _arrow(change)
    change_e = escape_markdown(f"{change:+.2f}%")
    return f"{label_e}: R$ {price} {arrow} {change_e}"


def format_crypto(crypto: dict) -> str:
    crypto = crypto or {}
    lines = ["📊 *Cripto*"]
    lines.append(_quote_line("₿ Bitcoin", crypto.get("btc")))
    lines.append(_quote_line("Ξ Ethereum", crypto.get("eth")))
    lines.append(_quote_line("◎ Solana", crypto.get("sol")))
    return "\n".join(lines)


def format_fx(fx: dict) -> str:
    fx = fx or {}
    lines = ["💱 *Câmbio*"]
    lines.append(_quote_line("💵 Dólar", fx.get("usdBrl")))
    lines.append(_quote_line("💶 Euro", fx.get("eurBrl")))
    return "\n".join(lines)


def format_market(data: dict) -> str:
    """Formats the full response from GET /api/market/summary."""
    data = data or {}
    crypto = data.get("crypto") or {}
    fx = data.get("fx") or {}
    metals = data.get("metals") or {}

    lines = ["📊 *Resumo dos Mercados*", ""]
    lines.append(_quote_line("₿ Bitcoin", crypto.get("btc")))
    lines.append(_quote_line("Ξ Ethereum", crypto.get("eth")))
    lines.append(_quote_line("◎ Solana", crypto.get("sol")))
    lines.append(_quote_line("💵 Dólar", fx.get("usdBrl")))
    lines.append(_quote_line("💶 Euro", fx.get("eurBrl")))
    lines.append(_quote_line("🥇 Ouro/oz", metals.get("goldBrlOz")))
    return "\n".join(lines)
