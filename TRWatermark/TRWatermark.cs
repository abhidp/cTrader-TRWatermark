using cAlgo.API;
using cAlgo.API.Internals;
using System;

namespace cAlgo
{
    [Indicator(IsOverlay = true, AccessRights = AccessRights.None)]
    public class TR_Watermark : Indicator
    {
        public enum TfStyle { TradingView, MetaTrader }
        public enum RowContent { Timeframe, Ticker, Exchange, CustomText, Countdown, Empty }
        public enum RowAlign { Left, Center, Right }

        // --- Global Style / layout
        [Parameter("Font Size", Group = "Watermark", DefaultValue = 25.0, MinValue = 8.0, MaxValue = 200.0, Step = 1.0)]
        public double FontSize { get; set; }

        [Parameter("Color", Group = "Watermark", DefaultValue = "#B3B3B3")]
        public Color FontColor { get; set; }

        [Parameter("Opacity (0-100%)", Group = "Watermark", DefaultValue = 30, MinValue = 0, MaxValue = 100)]
        public int OpacityPercent { get; set; }

        [Parameter("Vertical", Group = "Watermark", DefaultValue = VerticalAlignment.Top)]
        public VerticalAlignment VAlign { get; set; }

        [Parameter("Horizontal", Group = "Watermark", DefaultValue = HorizontalAlignment.Right)]
        public HorizontalAlignment HAlign { get; set; }

        [Parameter("Row Alignment", Group = "Watermark", DefaultValue = RowAlign.Center)]
        public RowAlign TextAlign { get; set; }

        [Parameter("Panel Width (px, 0=auto)", Group = "Watermark", DefaultValue = 200, MinValue = 0, MaxValue = 2000)]
        public int PanelWidthPx { get; set; }

        [Parameter("Timeframe Style", Group = "Watermark", DefaultValue = TfStyle.TradingView)]
        public TfStyle TimeframeStyle { get; set; }

        // --- Rows content
        [Parameter("Row 1", Group = "Rows", DefaultValue = RowContent.Ticker)]
        public RowContent Row1 { get; set; }

        [Parameter("Row 2", Group = "Rows", DefaultValue = RowContent.Timeframe)]
        public RowContent Row2 { get; set; }

        [Parameter("Row 3", Group = "Rows", DefaultValue = RowContent.Countdown)]
        public RowContent Row3 { get; set; }

        [Parameter("Custom Text", Group = "Rows", DefaultValue = "custom text")]
        public string CustomText { get; set; }

        // --- Per-row styles (font size overrides)
        [Parameter("Row 1 Font Size (0=inherit)", Group = "Rows/Style", DefaultValue = 0.0, MinValue = 0.0, MaxValue = 200.0, Step = 1.0)]
        public double Row1FontSize { get; set; }

        [Parameter("Row 2 Font Size (0=inherit)", Group = "Rows/Style", DefaultValue = 0.0, MinValue = 0.0, MaxValue = 200.0, Step = 1.0)]
        public double Row2FontSize { get; set; }

        [Parameter("Row 3 Font Size (0=inherit)", Group = "Rows/Style", DefaultValue = 15.0, MinValue = 0.0, MaxValue = 200.0, Step = 1.0)]
        public double Row3FontSize { get; set; }

        // --- Typography
        [Parameter("Bold", Group = "Typography", DefaultValue = false)]
        public bool IsBold { get; set; }

        [Parameter("Italic", Group = "Typography", DefaultValue = false)]
        public bool IsItalic { get; set; }

        [Parameter("Font Family", Group = "Typography", DefaultValue = "")]
        public string FontFamily { get; set; }

        // --- UI controls
        private StackPanel _panel;
        private TextBlock _t1, _t2, _t3;

        protected override void Initialize()
        {
            var color = ApplyOpacity(FontColor, OpacityPercent);

            _t1 = MakeTextBlock(color);
            _t2 = MakeTextBlock(color);
            _t3 = MakeTextBlock(color);

            _panel = new StackPanel
            {
                Orientation = Orientation.Vertical,
                VerticalAlignment = VAlign,
                HorizontalAlignment = HAlign,
                Margin = "10 10 10 10"
            };

            if (PanelWidthPx > 0)
                _panel.Width = PanelWidthPx;

            _panel.AddChild(_t1);
            _panel.AddChild(_t2);
            _panel.AddChild(_t3);

            Chart.AddControl(_panel);

            // 1s heartbeat for countdown
            Timer.Start(1);

            UpdateAll();
        }

        public override void Calculate(int index) => UpdateAll();

        protected override void OnTimer()
        {
            if (Row1 == RowContent.Countdown) _t1.Text = GetCountdownText();
            if (Row2 == RowContent.Countdown) _t2.Text = GetCountdownText();
            if (Row3 == RowContent.Countdown) _t3.Text = GetCountdownText();
        }

        private TextBlock MakeTextBlock(Color color) => new TextBlock
        {
            Text = "",
            ForegroundColor = color,
            FontSize = FontSize,
            FontWeight = IsBold ? FontWeight.Bold : FontWeight.Normal,
            FontStyle = IsItalic ? FontStyle.Italic : FontStyle.Normal,
            TextAlignment = ToTextAlignment(TextAlign),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = "0 0 0 0"
        };

        private void UpdateAll()
        {
            if (_panel.VerticalAlignment != VAlign) _panel.VerticalAlignment = VAlign;
            if (_panel.HorizontalAlignment != HAlign) _panel.HorizontalAlignment = HAlign;
            _panel.Width = PanelWidthPx > 0 ? PanelWidthPx : double.NaN;

            // Content
            SetRowText(_t1, Row1);
            SetRowText(_t2, Row2);
            SetRowText(_t3, Row3);

            // Styles
            var color = ApplyOpacity(FontColor, OpacityPercent);
            ApplyStyle(_t1, color, Row1FontSize);
            ApplyStyle(_t2, color, Row2FontSize);
            ApplyStyle(_t3, color, Row3FontSize);
        }

        private void ApplyStyle(TextBlock tb, Color color, double rowFontSizeOverride)
        {
            tb.ForegroundColor = color; // global color for now
            tb.FontSize = rowFontSizeOverride > 0 ? rowFontSizeOverride : FontSize;
            tb.FontWeight = IsBold ? FontWeight.Bold : FontWeight.Normal;
            tb.FontStyle = IsItalic ? FontStyle.Italic : FontStyle.Normal;
            tb.TextAlignment = ToTextAlignment(TextAlign);
            if (!string.IsNullOrWhiteSpace(FontFamily))
                tb.FontFamily = FontFamily;
        }

        private void SetRowText(TextBlock tb, RowContent c)
        {
            tb.Text = c switch
            {
                RowContent.Timeframe  => FormatTimeframe(TimeframeStyle),
                RowContent.Ticker     => SymbolName,
                RowContent.Exchange   => SafeBroker(),
                RowContent.CustomText => CustomText ?? string.Empty,
                RowContent.Countdown  => GetCountdownText(),
                _                     => string.Empty,
            };
        }

        private string SafeBroker()
        {
            try { return string.IsNullOrWhiteSpace(Account?.BrokerName) ? "Broker" : Account.BrokerName; }
            catch { return "Broker"; }
        }

        private string GetCountdownText()
        {
            var span = GetCurrentTimeframeSpan();
            if (span == null) return "—";

            var lastOpen = Bars.OpenTimes.LastValue;
            var serverNow = Server.Time;
            var nextClose = lastOpen + span.Value;

            if (serverNow >= nextClose)
            {
                var over = serverNow - nextClose;
                var remaining = span.Value - TimeSpan.FromTicks(Math.Min(span.Value.Ticks, over.Ticks));
                return FormatRemaining(remaining);
            }

            var rem = nextClose - serverNow;
            if (rem < TimeSpan.Zero) rem = TimeSpan.Zero;
            return FormatRemaining(rem);
        }

        private string FormatRemaining(TimeSpan rem)
        {
            if (rem.TotalHours >= 1.0)
                return string.Format("{0:D2}:{1:D2}:{2:D2}", (int)rem.TotalHours, rem.Minutes, rem.Seconds);
            return string.Format("{0:D2}:{1:D2}", (int)rem.TotalMinutes, rem.Seconds);
        }

        private TimeSpan? GetCurrentTimeframeSpan()
        {
            var s = TimeFrame.ShortName; // e.g., "m5", "h1", "D1", "W1", "Month1"
            if (string.IsNullOrEmpty(s)) return null;

            if (s.StartsWith("m") && int.TryParse(s.Substring(1), out var m) && m >= 1) return TimeSpan.FromMinutes(m);
            if (s.StartsWith("h") && int.TryParse(s.Substring(1), out var h) && h >= 1) return TimeSpan.FromHours(h);
            if ((s.StartsWith("D") || s.StartsWith("d")))
            {
                if (int.TryParse(s.Substring(1), out var d) && d >= 1) return TimeSpan.FromDays(d);
                return TimeSpan.FromDays(1);
            }
            return null; // skip W/MN as requested
        }

        private string FormatTimeframe(TfStyle style)
        {
            string s = TimeFrame.ShortName; // m15, h1, D1, W1, Month1
            if (s.StartsWith("m")) return style == TfStyle.TradingView ? s[1..] + "m" : "M" + s[1..];
            if (s.StartsWith("h")) return style == TfStyle.TradingView ? s[1..] + "H" : "H" + s[1..];
            if (s.StartsWith("D") || s.StartsWith("d")) return style == TfStyle.TradingView ? s[1..] + "D" : "D" + s[1..];
            if (s.StartsWith("W") || s.StartsWith("w")) return style == TfStyle.TradingView ? s[1..] + "W" : "W" + s[1..];
            if (s.StartsWith("Month", StringComparison.OrdinalIgnoreCase))
            {
                var n = s.Substring("Month".Length);
                return style == TfStyle.TradingView ? n + "M" : "MN";
            }
            return s;
        }

        private static TextAlignment ToTextAlignment(RowAlign a) => a switch
        {
            RowAlign.Left   => TextAlignment.Left,
            RowAlign.Center => TextAlignment.Center,
            RowAlign.Right  => TextAlignment.Right,
            _               => TextAlignment.Center
        };

        private Color ApplyOpacity(Color baseColor, int percent)
        {
            var p = Math.Max(0, Math.Min(100, percent));
            byte a = (byte)Math.Round(255 * (p / 100.0));
            return Color.FromArgb(a, baseColor.R, baseColor.G, baseColor.B);
        }
    }
}