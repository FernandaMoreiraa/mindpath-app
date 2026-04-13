// MindPath.Mobile — PersonalityResultView.xaml.cs
// Spider Chart (Radar) para Big Five (OCEAN) com SkiaSharp
// Melhorias de produção:
//   • Scores sempre sincronizados do ViewModel (sem valores hard-coded)
//   • Cálculo do raio adaptado à densidade real da tela (DeviceDisplay.MainDisplayInfo.Density)
//   • SKPaint descartados corretamente com 'using' (sem memory leaks)
//   • InitializeCommand chamado em OnNavigatedTo (não em OnAppearing, evita dupla chamada)
//   • Animação cancelada ao sair da tela

using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;
using MindPath.Mobile.ViewModels;

namespace MindPath.Mobile.Views;

public partial class PersonalityResultView : ContentPage
{
    // ─── Dados do gráfico
    private static readonly string[] TraitLabels =
        ["Abertura", "Conscienciosidade", "Extroversão", "Amabilidade", "Neuroticismo"];

    private static readonly SKColor[] TraitColors =
    [
        SKColor.Parse("#6B5CE7"),  // Openness          — Violeta
        SKColor.Parse("#0EA5E9"),  // Conscientiousness — Azul
        SKColor.Parse("#F59E0B"),  // Extraversion      — Âmbar
        SKColor.Parse("#10B981"),  // Agreeableness     — Verde
        SKColor.Parse("#EF4444"),  // Neuroticism       — Vermelho
    ];

    // Scores vivos — sempre lidos do ViewModel antes de cada frame
    private float[] _scores = new float[5];

    // Animação de entrada
    private float           _animProgress = 0f;
    private CancellationTokenSource? _animCts;

    // Tooltip: índice do traço tocado (-1 = nenhum)
    private int _touchedTrait = -1;

    public PersonalityResultView(PersonalityResultViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;

        // Reagir ao carregamento dos scores para atualizar o canvas
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PersonalityResultViewModel.ScoresArray))
            {
                SyncScores(vm);
                _ = AnimateChartInAsync();
            }
        };
    }

    // ─── Ciclo de vida

    protected override async void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        if (BindingContext is PersonalityResultViewModel vm)
        {
            await vm.InitializeCommand.ExecuteAsync(null);
        }
    }

    protected override void OnNavigatedFrom(NavigatedFromEventArgs args)
    {
        base.OnNavigatedFrom(args);
        // Cancela animação em andamento ao navegar para fora
        _animCts?.Cancel();
        _animCts?.Dispose();
        _animCts = null;
    }

    // ─── Sincronizar scores do ViewModel
    private void SyncScores(PersonalityResultViewModel vm)
    {
        var arr = vm.ScoresArray;
        if (arr?.Length == 5)
            Array.Copy(arr, _scores, 5);
    }

    // ─── Animação de entrada suave (0 → 1 em 900ms, ease-out cubic)
    private async Task AnimateChartInAsync()
    {
        _animCts?.Cancel();
        _animCts?.Dispose();
        _animCts = new CancellationTokenSource();
        var token = _animCts.Token;

        _animProgress = 0f;

        try
        {
            const int frames   = 60;
            const int duration = 900; // ms

            for (int i = 0; i <= frames; i++)
            {
                token.ThrowIfCancellationRequested();

                float t = (float)i / frames;
                _animProgress = 1f - MathF.Pow(1f - t, 3); // ease-out cubic

                SpiderCanvas?.InvalidateSurface();
                await Task.Delay(duration / frames, token);
            }
        }
        catch (OperationCanceledException) { /* navegação saiu da tela */ }
    }

    // ══════════════════════════════════════════════════
    // HANDLER PRINCIPAL — SkiaSharp PaintSurface
    // Todos os SKPaint são instâncias 'using' para evitar memory leaks
    // ══════════════════════════════════════════════════
    private void OnSpiderChartPaintSurface(object sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        var info   = e.Info;

        canvas.Clear(SKColors.Transparent);

        // Densidade da tela para garantir renderização nítida em qualquer DPI
        float density = (float)DeviceDisplay.MainDisplayInfo.Density;
        float cx      = info.Width  / 2f;
        float cy      = info.Height / 2f;
        float r       = MathF.Min(cx, cy) * 0.72f;

        int   sides = TraitLabels.Length;
        float angle = -MathF.PI / 2f;
        float step  = 2f * MathF.PI / sides;

        // Detecta modo escuro para cores do grid
        bool isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
        var gridColor  = isDark ? SKColor.Parse("#2C2C35") : SKColor.Parse("#E5E7EB");
        var axisColor  = isDark ? SKColor.Parse("#3A3A45") : SKColor.Parse("#D1D5DB");
        var labelColor = isDark ? SKColor.Parse("#D1D5DB") : SKColor.Parse("#374151");

        // ─── 1. Grid de fundo (5 anéis concêntricos)
        using var gridPaint = new SKPaint
        {
            IsAntialias = true,
            Style       = SKPaintStyle.Stroke,
            StrokeWidth = 0.5f * density,
            Color       = gridColor
        };

        for (int ring = 1; ring <= 5; ring++)
        {
            float rr   = r * ring / 5f;
            using var path = new SKPath();

            for (int i = 0; i < sides; i++)
            {
                float a = angle + step * i;
                float x = cx + rr * MathF.Cos(a);
                float y = cy + rr * MathF.Sin(a);
                if (i == 0) path.MoveTo(x, y); else path.LineTo(x, y);
            }
            path.Close();
            canvas.DrawPath(path, gridPaint);
        }

        // ─── 2. Linhas radiais (eixos)
        using var axisPaint = new SKPaint
        {
            IsAntialias = true,
            Style       = SKPaintStyle.Stroke,
            StrokeWidth = 0.5f * density,
            Color       = axisColor
        };

        for (int i = 0; i < sides; i++)
        {
            float a = angle + step * i;
            canvas.DrawLine(cx, cy,
                cx + r * MathF.Cos(a),
                cy + r * MathF.Sin(a),
                axisPaint);
        }

        // ─── 3. Área do radar com gradiente
        using var radarPath = new SKPath();
        float[] animated = _scores.Select(s => s * _animProgress).ToArray();

        for (int i = 0; i < sides; i++)
        {
            float a = angle + step * i;
            float x = cx + r * animated[i] * MathF.Cos(a);
            float y = cy + r * animated[i] * MathF.Sin(a);
            if (i == 0) radarPath.MoveTo(x, y); else radarPath.LineTo(x, y);
        }
        radarPath.Close();

        using var fillPaint = new SKPaint
        {
            IsAntialias = true,
            Style       = SKPaintStyle.Fill,
            Shader      = SKShader.CreateRadialGradient(
                new SKPoint(cx, cy), r,
                [SKColor.Parse("#6B5CE740"), SKColor.Parse("#10B98120")],
                null,
                SKShaderTileMode.Clamp)
        };
        canvas.DrawPath(radarPath, fillPaint);

        using var strokePaint = new SKPaint
        {
            IsAntialias = true,
            Style       = SKPaintStyle.Stroke,
            StrokeWidth = 2f * density,
            Color       = SKColor.Parse("#6B5CE7"),
            StrokeCap   = SKStrokeCap.Round,
            StrokeJoin  = SKStrokeJoin.Round
        };
        canvas.DrawPath(radarPath, strokePaint);

        // ─── 4. Pontos nos vértices
        for (int i = 0; i < sides; i++)
        {
            float a  = angle + step * i;
            float px = cx + r * animated[i] * MathF.Cos(a);
            float py = cy + r * animated[i] * MathF.Sin(a);
            float dotR = (_touchedTrait == i ? 10f : 7f) * density;

            using var dotFill = new SKPaint
            {
                IsAntialias = true,
                Style       = SKPaintStyle.Fill,
                Color       = TraitColors[i]
            };
            canvas.DrawCircle(px, py, dotR, dotFill);

            using var dotBorder = new SKPaint
            {
                IsAntialias = true,
                Style       = SKPaintStyle.Stroke,
                StrokeWidth = 2f * density,
                Color       = SKColors.White
            };
            canvas.DrawCircle(px, py, dotR, dotBorder);
        }

        // ─── 5. Labels externos (com percentual)
        float labelSize = 12f * density;
        float valueSize = 10f * density;

        using var labelPaint = new SKPaint
        {
            IsAntialias = true,
            TextSize    = labelSize,
            Typeface    = SKTypeface.FromFamilyName("sans-serif", SKFontStyle.Bold),
            TextAlign   = SKTextAlign.Center,
            Color       = labelColor
        };

        using var valuePaint = new SKPaint
        {
            IsAntialias = true,
            TextSize    = valueSize,
            Typeface    = SKTypeface.FromFamilyName("sans-serif", SKFontStyle.Normal),
            TextAlign   = SKTextAlign.Center
        };

        for (int i = 0; i < sides; i++)
        {
            float a      = angle + step * i;
            float labelR = r + 28f * density;
            float lx     = cx + labelR * MathF.Cos(a);
            float ly     = cy + labelR * MathF.Sin(a);

            labelPaint.Color = TraitColors[i];
            canvas.DrawText(TraitLabels[i], lx, ly, labelPaint);

            valuePaint.Color = TraitColors[i].WithAlpha(200);
            canvas.DrawText($"{(int)(_scores[i] * 100)}%", lx, ly + 14f * density, valuePaint);
        }

        // ─── 6. Tooltip ao toque
        if (_touchedTrait >= 0)
        {
            float a  = angle + step * _touchedTrait;
            float tx = cx + r * _scores[_touchedTrait] * MathF.Cos(a);
            float ty = cy + r * _scores[_touchedTrait] * MathF.Sin(a);

            using var tooltipBg = new SKPaint
            {
                IsAntialias = true,
                Style       = SKPaintStyle.Fill,
                Color       = TraitColors[_touchedTrait]
            };
            var rect = new SKRoundRect(
                new SKRect(tx - 52, ty - 38, tx + 52, ty - 12), 8);
            canvas.DrawRoundRect(rect, tooltipBg);

            using var ttText = new SKPaint
            {
                IsAntialias = true,
                Color       = SKColors.White,
                TextSize    = 12f * density,
                TextAlign   = SKTextAlign.Center
            };
            canvas.DrawText(
                $"{TraitLabels[_touchedTrait]}: {(int)(_scores[_touchedTrait] * 100)}%",
                tx, ty - 22, ttText);
        }
    }

    // ─── Detectar toque nos pontos do radar
    private void OnSpiderChartTouch(object sender, SKTouchEventArgs e)
    {
        if (e.ActionType != SKTouchAction.Pressed) return;

        var   info  = SpiderCanvas.CanvasSize;
        float cx    = info.Width  / 2f;
        float cy    = info.Height / 2f;
        float r     = MathF.Min(cx, cy) * 0.72f;
        float angle = -MathF.PI / 2f;
        float step  = 2f * MathF.PI / TraitLabels.Length;

        _touchedTrait = -1;

        for (int i = 0; i < TraitLabels.Length; i++)
        {
            float a  = angle + step * i;
            float px = cx + r * _scores[i] * MathF.Cos(a);
            float py = cy + r * _scores[i] * MathF.Sin(a);
            float dist = MathF.Sqrt(
                MathF.Pow(e.Location.X - px, 2) +
                MathF.Pow(e.Location.Y - py, 2));

            if (dist < 24f)
            {
                _touchedTrait = i;
                break;
            }
        }

        SpiderCanvas.InvalidateSurface();
        e.Handled = true;
    }
}
