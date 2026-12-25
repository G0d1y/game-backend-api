#:sdk Microsoft.NET.Sdk.Web

// Learning demo, not part of the real API: the same purchase, once as GET and once as POST.
var app = WebApplication.Create(args);
int coins = 200;

app.MapGet("/", () => Page("به فروشگاه خوش اومدی"));

app.MapGet("/buy-get", () => Buy("GET"));
app.MapPost("/buy-post", () => Buy("POST"));

app.MapPost("/reset", () => { coins = 200; return Page("سکه‌ها دوباره ۲۰۰ تا شد"); });

app.Run("http://localhost:5050");

IResult Buy(string method)
{
    if (coins < 50) return Page("سکه کافی نیست!");
    coins -= 50;
    return Page($"یه مهره با {method} خریدی، ۵۰ سکه کم شد");
}

IResult Page(string message) => Results.Content($"""
    <!doctype html>
    <html lang="fa" dir="rtl">
    <head><meta charset="utf-8"><title>GET / POST</title></head>
    <body style="font-family:Tahoma;text-align:center;padding-top:60px;font-size:20px">
      <h1>سکه‌های علی: {coins}</h1>
      <p>{message}</p>
      <form method="get" action="/buy-get"><button style="font-size:20px;margin:8px">خرید با GET</button></form>
      <form method="post" action="/buy-post"><button style="font-size:20px;margin:8px">خرید با POST</button></form>
      <form method="post" action="/reset"><button style="margin:30px">از اول (۲۰۰ سکه)</button></form>
    </body>
    </html>
    """, "text/html; charset=utf-8");
