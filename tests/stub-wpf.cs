// Stub MÍNIMO da API do WPF usada pelo App.cs, só para o mcs conferir nomes e tipos. Não vai no pacote.
using System;
using System.Collections;
namespace System.Windows {
  public struct Point { public double X, Y; public Point(double x, double y) { X = x; Y = y; } }
  public struct Thickness { public Thickness(double l, double t, double r, double b) { } }
  public struct Int32Rect { public static Int32Rect Empty; }
  public struct Matrix { public Point Transform(Point p) { return p; } }
  public struct Duration { public Duration(TimeSpan t) { } }
  public enum Visibility { Visible, Hidden, Collapsed }
  public enum VerticalAlignment { Top, Center, Bottom, Stretch }
  public enum TextAlignment { Left, Right, Center, Justify }
  public enum TextTrimming { None, CharacterEllipsis, WordEllipsis }
  public enum MessageBoxButton { OK, YesNo }
  public enum MessageBoxImage { None, Error, Warning }
  public enum MessageBoxResult { None, OK, No, Yes }
  public class DependencyProperty { }
  public class DependencyObject { }
  public class Freezable : DependencyObject { public void Freeze() { } }
  public class RoutedEventArgs : EventArgs { public bool Handled { get; set; } }
  public delegate void RoutedEventHandler(object s, RoutedEventArgs e);
  public class SizeChangedEventArgs : RoutedEventArgs { }
  public delegate void SizeChangedEventHandler(object s, SizeChangedEventArgs e);
  public class DragEventArgs : RoutedEventArgs { public IDataObject Data { get { return null; } } }
  public delegate void DragEventHandler(object s, DragEventArgs e);
  public interface IDataObject { bool GetDataPresent(string f); object GetData(string f); }
  public static class DataFormats { public static readonly string FileDrop = "FileDrop"; }
  public class Style { }
  public static class SystemParameters { public static bool ClientAreaAnimation { get { return true; } } public static Media.Color WindowGlassColor { get { return new Media.Color(); } } }
  public static class MessageBox {
    public static MessageBoxResult Show(string t, string c, MessageBoxButton b, MessageBoxImage i) { return 0; }
    public static MessageBoxResult Show(Window o, string t, string c, MessageBoxButton b, MessageBoxImage i, MessageBoxResult d) { return 0; }
  }
  public static class Clipboard { public static bool ContainsFileDropList() { return false; } public static Collections.Specialized.StringCollection GetFileDropList() { return null; } }
  public class PresentationSource { public static PresentationSource FromVisual(Media.Visual v) { return null; } public Media.CompositionTarget CompositionTarget { get { return null; } } }
  public class UIElement : Media.Visual {
    public double Opacity; public Visibility Visibility; public Media.Transform RenderTransform; public bool IsEnabled; public bool IsKeyboardFocused; public bool AllowDrop; public bool Focusable;
    public static readonly DependencyProperty OpacityProperty = null;
    public bool Focus() { return true; }
    public void BeginAnimation(DependencyProperty p, Media.Animation.AnimationTimeline a) { }
    public event Input.MouseButtonEventHandler MouseLeftButtonUp; public event Input.MouseButtonEventHandler MouseRightButtonUp;
    public event Input.KeyEventHandler PreviewKeyDown; public event DragEventHandler Drop;
  }
  public class FrameworkElement : UIElement {
    public double Width, Height, ActualWidth, ActualHeight; public Thickness Margin; public VerticalAlignment VerticalAlignment; public object Tag; public object ToolTip;
    public Style Style; public object FindName(string n) { return null; } public object FindResource(object k) { return null; }
    public event SizeChangedEventHandler SizeChanged; public event RoutedEventHandler Loaded;
  }
  public class Application { public event Threading.DispatcherUnhandledExceptionEventHandler DispatcherUnhandledException; public int Run(Window w) { return 0; } }
  public class Window : Controls.ContentControl {
    public double Left, Top; public bool IsActive { get { return true; } } public Threading.Dispatcher Dispatcher { get { return null; } }
    public bool Activate() { return true; } public void Close() { } public void UpdateLayout() { }
    public event ComponentModel.CancelEventHandler Closing; public event EventHandler Deactivated;
  }
}
namespace System.Windows.Controls {
  public enum Orientation { Horizontal, Vertical }
  public class Control : FrameworkElement { public Media.Brush Background; }
  public class ContentControl : Control { public object Content; }
  public class Border : FrameworkElement { public UIElement Child; }
  public class Image : FrameworkElement { public Media.ImageSource Source; }
  public class TextBlock : FrameworkElement { public string Text; public TextAlignment TextAlignment; public TextTrimming TextTrimming; public Media.Brush Background; }
  public class UIElementCollection : IEnumerable { public int Add(UIElement e) { return 0; } public void RemoveAt(int i) { } public void Insert(int i, UIElement e) { } public UIElement this[int i] { get { return null; } } public IEnumerator GetEnumerator() { return null; } }
  public class Panel : FrameworkElement { public UIElementCollection Children { get { return null; } } }
  public class StackPanel : Panel { public Orientation Orientation; }
  public delegate void TextChangedEventHandler(object s, TextChangedEventArgs e);
  public class TextChangedEventArgs : RoutedEventArgs { }
  public class TextBox : Control { public string Text; public int CaretIndex; public bool IsEnabled; public void Clear() { } public void SelectAll() { } public event TextChangedEventHandler TextChanged; }
  public class Button : ContentControl { public event RoutedEventHandler Click; }
  public class ItemCollection : IEnumerable { public int Count { get { return 0; } } public void Clear() { } public int Add(object o) { return 0; } public object this[int i] { get { return null; } } public IEnumerator GetEnumerator() { return null; } }
  public class ListBoxItem : ContentControl { public bool IsSelected; }
  public class ListBox : Control { public ItemCollection Items { get { return null; } } public int SelectedIndex; public object SelectedItem; public void ScrollIntoView(object o) { } }
  public class MenuItem : Control { public object Header; public event RoutedEventHandler Click; }
  public class ContextMenu : Control { public ItemCollection Items { get { return null; } } public bool IsOpen; public UIElement PlacementTarget; public event RoutedEventHandler Closed; }
}
namespace System.Windows.Automation { public static class AutomationProperties { public static void SetName(DependencyObject o, string n) { } } }
namespace System.Windows.Markup { public static class XamlReader { public static object Parse(string s) { return null; } } }
namespace System.Windows.Input {
  public enum Key { Escape, Back, Down, Up, PageDown, PageUp, Home, End, Return, F2, Delete, Apps, V }
  [Flags] public enum ModifierKeys { None = 0, Control = 2 }
  public class KeyEventArgs : RoutedEventArgs { public Key Key { get { return 0; } } public bool IsRepeat { get { return false; } } }
  public delegate void KeyEventHandler(object s, KeyEventArgs e);
  public class MouseButtonEventArgs : RoutedEventArgs { }
  public delegate void MouseButtonEventHandler(object s, MouseButtonEventArgs e);
  public static class Keyboard { public static ModifierKeys Modifiers { get { return 0; } } }
}
namespace System.Windows.Threading {
  public enum DispatcherPriority { Background = 4, Input = 5 }
  public class Dispatcher { public object BeginInvoke(DispatcherPriority p, Delegate d) { return null; } }
  public class DispatcherUnhandledExceptionEventArgs : EventArgs { public bool Handled { get; set; } public Exception Exception { get { return null; } } }
  public delegate void DispatcherUnhandledExceptionEventHandler(object s, DispatcherUnhandledExceptionEventArgs e);
  public class DispatcherTimer { public TimeSpan Interval; public void Start() { } public void Stop() { } public event EventHandler Tick; }
}
namespace System.Windows.Media {
  public struct Color { }
  public class Visual : Windows.DependencyObject { }
  public class Brush : Windows.Freezable { }
  public static class Brushes { public static Brush Transparent { get { return null; } } }
  public class Transform : Windows.Freezable { }
  public class TranslateTransform : Transform { public static readonly Windows.DependencyProperty YProperty = null; public void BeginAnimation(Windows.DependencyProperty p, Animation.AnimationTimeline a) { } }
  public class CompositionTarget { public Windows.Matrix TransformFromDevice { get { return new Windows.Matrix(); } } }
  public class ImageSource : Windows.Freezable { }
}
namespace System.Windows.Media.Animation {
  public class AnimationTimeline : Windows.Freezable { public TimeSpan? BeginTime; }
  public class EasingFunctionBase : Windows.Freezable { }
  public class CubicEase : EasingFunctionBase { }
  public class DoubleAnimation : AnimationTimeline { public DoubleAnimation(double f, double t, Windows.Duration d) { } public EasingFunctionBase EasingFunction; }
}
namespace System.Windows.Media.Imaging {
  public class BitmapSource : Windows.Media.ImageSource { }
  public class BitmapSizeOptions { public static BitmapSizeOptions FromEmptyOptions() { return null; } }
}
namespace System.ComponentModel { public class CancelEventArgs : EventArgs { } public delegate void CancelEventHandler(object s, CancelEventArgs e); }
namespace Microsoft.VisualBasic.FileIO {
  public enum UIOption { OnlyErrorDialogs } public enum RecycleOption { SendToRecycleBin }
  public static class FileSystem { public static void DeleteFile(string p, UIOption u, RecycleOption r) { } public static void DeleteDirectory(string p, UIOption u, RecycleOption r) { } }
}
namespace System.Windows.Interop { public static class Imaging { public static Windows.Media.Imaging.BitmapSource CreateBitmapSourceFromHBitmap(IntPtr h, IntPtr p, Windows.Int32Rect r, Windows.Media.Imaging.BitmapSizeOptions o) { return null; } } }
