using System.Net;

using Avalonia.Media;

namespace EveIncomeCockpit.App.Theming;

/// <summary>
/// The page the browser shows after the EVE login, in the colours of the active theme and the app's language, so
/// it looks like part of the app instead of a bare white page.
/// </summary>
public static class LoginDonePage
{
    public static string Html(ThemePalette theme)
    {
        ArgumentNullException.ThrowIfNull(theme);

        var title = WebUtility.HtmlEncode(UiText.LoginDoneTitle);
        var hint = WebUtility.HtmlEncode(UiText.LoginDoneHint);

        return $$"""
            <!doctype html>
            <html lang="{{Localization.UiLanguages.Code(UiText.Language)}}">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>Eve Income Cockpit</title>
            <style>
            body { margin: 0; min-height: 100vh; display: flex; align-items: center; justify-content: center;
                   background: {{Css(theme.Background)}}; color: {{Css(theme.Text)}};
                   font-family: system-ui, -apple-system, "Segoe UI", sans-serif; }
            .card { background: {{Css(theme.Panel)}}; border: 1px solid {{Css(theme.Line)}}; border-radius: {{(int)theme.Radius.TopLeft}}px;
                    padding: 32px 40px; max-width: 420px; text-align: center; }
            .logo { width: 40px; height: 40px; margin: 0 auto 16px; border-radius: {{(int)theme.Radius.TopLeft}}px; background: {{Css(theme.Accent)}}; }
            h1 { margin: 0 0 8px; font-size: 20px; color: {{Css(theme.Strong)}}; }
            p { margin: 0; color: {{Css(theme.Muted)}}; }
            </style>
            </head>
            <body>
            <div class="card"><div class="logo"></div><h1>{{title}}</h1><p>{{hint}}</p></div>
            </body>
            </html>
            """;
    }

    private static string Css(Color color)
    {
        return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
    }
}
