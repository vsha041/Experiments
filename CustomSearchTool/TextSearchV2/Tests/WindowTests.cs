using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ICSharpCode.AvalonEdit;
using NUnit.Framework;

namespace TextSearchV2.Tests;

public class WindowTests
{
    [Test, Apartment(ApartmentState.STA), NonParallelizable]
    public void RealWindowSearchAndNavigation()
    {
        var root = Directory.CreateTempSubdirectory("TextSearchV2Window-").FullName;
        var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var prior = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(app.Dispatcher));
        app.InitializeComponent();
        new Preferences { Editor = "" }.Save(Path.Combine(root, "prefs.json"));
        var window = new MainWindow(Path.Combine(root, "prefs.json"))
        {
            ShowInTaskbar = false, ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -10000, Top = -10000, Width = 1080, Height = 660
        };
        T Find<T>(string name) where T : class => (T)window.FindName(name);
        void Press(string name) => Find<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        void WaitUntil(Func<bool> ready)
        {
            var timer = Stopwatch.StartNew();
            while (!ready() && timer.Elapsed < TimeSpan.FromSeconds(10))
            {
                window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
                Thread.Sleep(10);
            }
            Assert.That(ready(), Is.True, Find<TextBlock>("Status").Text);
        }
        try
        {
            window.Show();
            File.WriteAllText(Path.Combine(root, "MessageWindow.cs"),
                "using System;\n\npublic class MessageWindow\n{\n    public void Open()\n    {\n        throw new InvalidOperationException();\n    }\n\n    // Another exception\n}\n");
            File.WriteAllText(Path.Combine(root, "Other.txt"), "exception");
            Find<TextBox>("Roots").Text = root;
            Find<TextBox>("Names").Text = "*.cs";
            Find<TextBox>("ContentTerm").Text = "exception";
            Press("Start");
            var grid = Find<DataGrid>("Results");
            var viewer = Find<TextEditor>("Viewer");
            WaitUntil(() => Find<Button>("Start").IsEnabled && Find<Button>("Next").IsEnabled);
            Assert.That(grid.Items.Count, Is.EqualTo(1));
            Assert.That(Find<TextBlock>("HitInfo").Text, Is.EqualTo("1 / 2"), Find<TextBlock>("Notice").Text);
            Assert.That(viewer.IsReadOnly, Is.True);
            Assert.That(viewer.SyntaxHighlighting, Is.Not.Null);
            Assert.That(viewer.TextArea.Caret.Line, Is.EqualTo(7));
            Press("Next");
            Assert.That(viewer.TextArea.Caret.Line, Is.EqualTo(10));
            Press("Next");
            Assert.That(viewer.TextArea.Caret.Line, Is.EqualTo(7));
            Press("Prev");
            Assert.That(viewer.TextArea.Caret.Line, Is.EqualTo(10));
            Press("Prev");
            window.UpdateLayout();
            if (Environment.GetEnvironmentVariable("TEXTSEARCH_TEST_IMAGE") is string output)
            {
                var content = (FrameworkElement)window.Content;
                var bitmap = new RenderTargetBitmap((int)content.ActualWidth, (int)content.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(content);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using var stream = File.Create(output);
                encoder.Save(stream);
            }
            var sample = Path.Combine(root, "MessageWindow.cs");
            File.SetAttributes(sample, FileAttributes.Offline);
            try
            {
                // A previously local selection must be checked again on editor launch.
                Assert.That(FileAccessPolicy.Inspect(sample), Is.EqualTo(FileAvailability.OnlineOnly));
                Press("OpenEditor");
                Assert.That(Find<Button>("OpenEditor").IsEnabled, Is.False);
                Assert.That(Find<TextBlock>("Notice").Text, Does.Contain("Online-only"));
                Find<TextBox>("ContentTerm").Clear();
                Press("Start");
                WaitUntil(() => Find<Button>("Start").IsEnabled &&
                    Find<TextBlock>("Notice").Visibility == Visibility.Visible);
                Assert.That(grid.Items.Count, Is.EqualTo(1));
                Assert.That(viewer.Text, Is.Empty);
                Assert.That(Find<TextBlock>("Notice").Text, Does.Contain("Online-only"));
                Assert.That(Find<Button>("OpenEditor").IsEnabled, Is.False);
                Assert.That(Find<Button>("Next").IsEnabled, Is.False);
                Assert.That(Find<TextBlock>("Status").Text, Does.Contain("0 cloud skipped"));
                Find<TextBox>("ContentTerm").Text = "exception";
                Press("Start");
                WaitUntil(() => Find<Button>("Start").IsEnabled);
                Assert.That(grid.Items.Count, Is.Zero);
                Assert.That(Find<TextBlock>("Status").Text, Does.Contain("1 cloud skipped"));
            }
            finally { File.SetAttributes(sample, FileAttributes.Normal); }
            Press("Start");
            WaitUntil(() => Find<Button>("Start").IsEnabled && Find<Button>("Next").IsEnabled);
            Assert.That(Find<Button>("OpenEditor").IsEnabled, Is.True);
            Assert.That(Find<TextBlock>("Notice").Visibility, Is.EqualTo(Visibility.Collapsed));
        }
        finally
        {
            window.Close();
            app.Shutdown();
            SynchronizationContext.SetSynchronizationContext(prior);
            Directory.Delete(root, true);
        }
    }
}
