using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

class App {
 [STAThread] static void Main() { new Application().Run(new Tool()); }
}
class Tool : Window {
 Grid root = new Grid(); Button fullButton; bool fullscreen; WindowStyle oldStyle; ResizeMode oldResize; WindowState oldState; Rect oldBounds; MediaElement video; DispatcherTimer timer = new DispatcherTimer();
 Stopwatch clock = new Stopwatch(); TextBlock status, count, scoreText; Border fill; int score; Random rng = new Random();
 string assets = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Assets");
 string[] messages = {"Downloading...", "Downloading shaders...", "Downloading world data...", "Downloading textures...", "Downloading audio...", "Installing game assets...", "Verifying files..."};
 public Tool() { Title="GTA VI"; Width=1100; Height=650; MinWidth=640; MinHeight=400; WindowStartupLocation=WindowStartupLocation.CenterScreen; Background=Brushes.Black; Content=root;
  fullButton=new Button { Content="⛶  Full screen", FontSize=14, Padding=new Thickness(12,6,12,6), Margin=new Thickness(8), HorizontalAlignment=HorizontalAlignment.Right, VerticalAlignment=VerticalAlignment.Top, Opacity=0.9 };
  Panel.SetZIndex(fullButton,100); root.Children.Add(fullButton);
  fullButton.Click+=delegate { ToggleFullscreen(); };
  PreviewKeyDown+=delegate(object sender, System.Windows.Input.KeyEventArgs e) { if(e.Key==System.Windows.Input.Key.F11) { ToggleFullscreen(); e.Handled=true; } else if(e.Key==System.Windows.Input.Key.Escape && fullscreen) { ToggleFullscreen(); e.Handled=true; } };
  Loaded += delegate { Intro("first_intro.mp4", true); }; Closed += delegate { timer.Stop(); if(video!=null) video.Close(); }; timer.Interval=TimeSpan.FromMilliseconds(100); timer.Tick+=Tick; }
 void Clear() { timer.Stop(); if(video!=null) {video.Close(); video=null;} root.Children.Clear(); root.Children.Add(fullButton); }
 void ToggleFullscreen() {
  if(!fullscreen) {
   oldStyle=WindowStyle; oldResize=ResizeMode; oldState=WindowState; oldBounds=RestoreBounds;
   WindowState=WindowState.Normal; WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize; WindowState=WindowState.Maximized;
   fullscreen=true; fullButton.Content="Exit full screen";
  } else {
   WindowState=WindowState.Normal; WindowStyle=oldStyle; ResizeMode=oldResize;
   if(!oldBounds.IsEmpty) { Left=oldBounds.Left; Top=oldBounds.Top; Width=oldBounds.Width; Height=oldBounds.Height; }
   WindowState=oldState; fullscreen=false; fullButton.Content="⛶  Full screen";
  }
 }
 void Intro(string file, bool first) {
  Clear(); var v=new MediaElement { LoadedBehavior=MediaState.Manual, UnloadedBehavior=MediaState.Manual, Stretch=Stretch.Uniform, Source=new Uri(Path.Combine(assets,file)) }; video=v; root.Children.Add(v);
  v.MediaEnded += delegate { if(video!=v) return; if(first) Menu(); else Game(); };
  v.MediaFailed += delegate(object s, ExceptionRoutedEventArgs e) { if(video!=v)return; Clear(); var p=new StackPanel { VerticalAlignment=VerticalAlignment.Center, HorizontalAlignment=HorizontalAlignment.Center }; root.Children.Add(p); p.Children.Add(Label("Video could not play. Check Windows media codecs and the Assets folder.",18)); var b=Button("Retry"); p.Children.Add(b); b.Click+=delegate { Intro(file,first); }; };
  v.Loaded += delegate { if(video==v) v.Play(); };
 }
 TextBlock Label(string s,double size) { return new TextBlock { Text=s, FontSize=size, Foreground=Brushes.White, FontWeight=FontWeights.SemiBold, Margin=new Thickness(8), TextWrapping=TextWrapping.Wrap }; }
 Button Button(string s) { return new Button { Content=s, FontSize=24, Padding=new Thickness(28,12,28,12), Margin=new Thickness(8), MinWidth=150, Cursor=System.Windows.Input.Cursors.Hand }; }
 void BackgroundImage() { var img=new Image { Stretch=Stretch.UniformToFill, Source=new BitmapImage(new Uri(Path.Combine(assets,"background.png"))) }; root.Children.Add(img); }
 static SolidColorBrush Ink(string hex) { return (SolidColorBrush)new BrushConverter().ConvertFromString(hex); }
 void Animate(Animatable obj, DependencyProperty prop, double from, double to, double seconds, bool repeat) {
  var a=new DoubleAnimation(from,to,TimeSpan.FromSeconds(seconds)); if(repeat) a.RepeatBehavior=RepeatBehavior.Forever; obj.BeginAnimation(prop,a);
 }
 void Menu() {
  Clear(); BackgroundImage();
  var b=new Button { Content="INSTALL   ›", FontSize=23, FontWeight=FontWeights.Bold, Foreground=Brushes.White, Background=Ink("#9B246C"), BorderBrush=Ink("#FF8FC5"), BorderThickness=new Thickness(2), Padding=new Thickness(40,13,40,13), HorizontalAlignment=HorizontalAlignment.Center, VerticalAlignment=VerticalAlignment.Bottom, Margin=new Thickness(0,0,0,42), Cursor=System.Windows.Input.Cursors.Hand };
  b.Effect=new DropShadowEffect { Color=Color.FromRgb(255,55,153), BlurRadius=24, ShadowDepth=0, Opacity=.85 };
  b.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(
   "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type Button}'><Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='12' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border></ControlTemplate>");
  root.Children.Add(b);
  b.MouseEnter+=delegate { b.Background=Ink("#D83786"); };
  b.MouseLeave+=delegate { b.Background=Ink("#9B246C"); };
  b.Click+=delegate {
   b.IsEnabled=false; var scale=new ScaleTransform(1,1); b.RenderTransformOrigin=new Point(.5,.5); b.RenderTransform=scale;
   Animate(scale,ScaleTransform.ScaleXProperty,.9,1,.22,false); Animate(scale,ScaleTransform.ScaleYProperty,.9,1,.22,false);
   var delay=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(240) }; delay.Tick+=delegate { delay.Stop(); Download(); }; delay.Start();
  };
 }
 void Download() {
  Clear(); BackgroundImage();
  var panel=new Border { HorizontalAlignment=HorizontalAlignment.Left, VerticalAlignment=VerticalAlignment.Center, Width=340, Margin=new Thickness(28,0,0,0), Background=new SolidColorBrush(Color.FromArgb(235,23,15,42)), BorderBrush=Ink("#D64B9D"), BorderThickness=new Thickness(1,1,1,2), CornerRadius=new CornerRadius(14), Padding=new Thickness(20), Effect=new DropShadowEffect { BlurRadius=24, ShadowDepth=4, Opacity=.55 } };
  root.Children.Add(panel); var p=new StackPanel(); panel.Child=p;
  var tag=Label("GTA VI  /  INSTALLATION",12); tag.Foreground=Ink("#FF9CCB"); tag.Margin=new Thickness(0,0,0,10); p.Children.Add(tag);
  status=Label("Downloading...",24); status.Margin=new Thickness(0,0,0,5); p.Children.Add(status);
  count=Label("0.0 / 209 GB",16); count.Foreground=Ink("#E6D9EF"); count.Margin=new Thickness(0,0,0,12); p.Children.Add(count);
  var track=new Border { Height=9, CornerRadius=new CornerRadius(5), Background=Ink("#473451"), ClipToBounds=true };
  var barGrid=new Grid(); track.Child=barGrid;
  fill=new Border { Width=0, HorizontalAlignment=HorizontalAlignment.Left, CornerRadius=new CornerRadius(5), Background=new LinearGradientBrush(Colors.DeepPink,Colors.Orange,0) };
  barGrid.Children.Add(fill);
  var shine=new Border { Width=28, HorizontalAlignment=HorizontalAlignment.Left, Background=new LinearGradientBrush(Colors.Transparent,Color.FromArgb(150,255,255,255),0), IsHitTestVisible=false };
  var sweep=new TranslateTransform(); shine.RenderTransform=sweep; barGrid.Children.Add(shine); p.Children.Add(track);
  Animate(sweep,TranslateTransform.XProperty,-28,300,1.6,true);
  panel.Opacity=0; panel.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromSeconds(.35)));
  clock.Restart(); timer.Start();
 }
 void Tick(object sender, EventArgs e) {
  double f=Math.Min(1,clock.Elapsed.TotalSeconds/600.0);
  fill.Width=300*f; count.Text=(209*f).ToString("F1")+" / 209 GB";
  int sec=(int)clock.Elapsed.TotalSeconds;
  status.Text=messages[(sec/3)%messages.Length].TrimEnd('.')+new string('.', (sec%3)+1);
  if(f>=1) { timer.Stop(); clock.Stop(); Intro("second_intro.mp4",false); }
 }
 void Game() { Clear(); BackgroundImage(); score=0; var field=new Canvas { Background=Brushes.Transparent }; root.Children.Add(field); scoreText=Label("Click the target!  Score: 0",22); scoreText.Background=Brushes.Black; Canvas.SetLeft(scoreText,15); Canvas.SetTop(scoreText,15); field.Children.Add(scoreText); var target=Button("Hit!"); target.MinWidth=75; target.FontSize=18; target.Padding=new Thickness(10); field.Children.Add(target); Action move=delegate { Canvas.SetLeft(target,20+rng.NextDouble()*Math.Max(1,field.ActualWidth-150)); Canvas.SetTop(target,85+rng.NextDouble()*Math.Max(1,field.ActualHeight-160)); }; field.Loaded+=delegate {move();}; target.Click+=delegate { score++; scoreText.Text="Click the target!  Score: "+score; move(); }; }
}
