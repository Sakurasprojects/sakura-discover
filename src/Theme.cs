// Colors, animated control styles, motion helpers, the blossom logo, falling petals and the built-in cursor art.
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace SakuraDiscover
{
    public static class Theme
    {
        public static Color Hex(string value) { return (Color)ColorConverter.ConvertFromString(value); }

        static void Set(ResourceDictionary r, string key, Color color)
        {
            var brush = new SolidColorBrush(color); brush.Freeze();
            r[key] = brush;
        }

        static Color Mix(Color a, Color b, double t)
        {
            return Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
        }

        public static void Apply(ResourceDictionary r, Settings s)
        {
            // window, panel (glass), card, hover, text, muted, pink accent, lavender accent, line
            string[] p;
            if (s.Theme == "Dawn") p = new[] { "#FBF7FF", "#FFFFFF", "#FFFFFF", "#F2EBFA", "#251E2E", "#7B6F88", "#EE5F9F", "#8B6CF0", "#E4DAEF" };
            else if (s.Theme == "Sakura") p = new[] { "#22121B", "#2E1A25", "#38212E", "#452A39", "#FFF1F7", "#D0AABD", "#FF9EC4", "#FFC6DC", "#563A48" };
            else p = new[] { "#0E0A15", "#191222", "#211A2D", "#2C2339", "#F6F1FC", "#A99EBB", "#FF8DC0", "#B49CFF", "#382D48" };

            var pink = Hex(p[6]);
            var lavender = Hex(p[7]);
            var window = Hex(p[0]);
            window.A = 0xF2;
            var glass = Hex(p[1]);
            glass.A = 0xC8;
            var card = Hex(p[2]);
            card.A = 0xE6;

            Set(r, "WindowBg", window);
            Set(r, "PanelBg", glass);
            Set(r, "CardBg", card);
            Set(r, "HoverBg", Hex(p[3]));
            Set(r, "TextFg", Hex(p[4]));
            Set(r, "MutedFg", Hex(p[5]));
            Set(r, "Accent", pink);
            Set(r, "Accent2", lavender);
            Set(r, "Line", Hex(p[8]));
            Set(r, "OnAccent", Colors.White);
            r["AccentColor"] = pink;
            r["Accent2Color"] = lavender;

            // The signature look: a pink-to-lavender gradient on everything that matters.
            var gradient = new LinearGradientBrush(pink, lavender, new Point(0, 0), new Point(1, 1));
            gradient.Freeze();
            r["ButtonBg"] = gradient;
            r["AccentGrad"] = gradient;
            r["Glow"] = new SolidColorBrush(Colors.Transparent);
        }

        // The XAML below uses short tags that are expanded here:
        //   <Fx T='name' P='property' To='value' Ms='duration' [E='Back']/>  one eased animation
        //   <Enter>...</Enter> and <Exit>...</Exit>                          a trigger's enter and exit storyboards
        public static ResourceDictionary Styles()
        {
            var xaml = Regex.Replace(StyleXaml, "<Fx T='([^']*)' P='([^']*)' To='([^']*)' Ms='(\\d+)'(?: E='(\\w+)')?/>", m =>
            {
                var ms = Motion.Enabled ? int.Parse(m.Groups[4].Value) : 0;
                var ease = m.Groups[5].Value == "Back" ? "<BackEase EasingMode='EaseOut' Amplitude='0.35'/>" : "<CubicEase EasingMode='EaseOut'/>";
                return "<DoubleAnimation Storyboard.TargetName='" + m.Groups[1].Value + "' Storyboard.TargetProperty='" + m.Groups[2].Value
                    + "' To='" + m.Groups[3].Value + "' Duration='" + TimeSpan.FromMilliseconds(ms) + "'><DoubleAnimation.EasingFunction>"
                    + ease + "</DoubleAnimation.EasingFunction></DoubleAnimation>";
            });
            xaml = xaml.Replace("<Enter>", "<Trigger.EnterActions><BeginStoryboard><Storyboard>")
                .Replace("</Enter>", "</Storyboard></BeginStoryboard></Trigger.EnterActions>")
                .Replace("<Exit>", "<Trigger.ExitActions><BeginStoryboard><Storyboard>")
                .Replace("</Exit>", "</Storyboard></BeginStoryboard></Trigger.ExitActions>")
                .Replace("{PopupMotion}", Motion.Enabled ? "Slide" : "None")
                .Replace("<Twinkle/>", Motion.Enabled ? Twinkle : "");
            return (ResourceDictionary)XamlReader.Parse(xaml);
        }

        const string Twinkle = @"
          <EventTrigger RoutedEvent='FrameworkElement.Loaded'>
            <BeginStoryboard><Storyboard RepeatBehavior='Forever' AutoReverse='True'>
              <DoubleAnimation Storyboard.TargetName='s1' Storyboard.TargetProperty='Opacity' From='0.95' To='0.25' Duration='0:0:1.4'/>
              <DoubleAnimation Storyboard.TargetName='s2' Storyboard.TargetProperty='Opacity' From='0.25' To='0.95' Duration='0:0:1.4'/>
            </Storyboard></BeginStoryboard>
          </EventTrigger>";

        const string StyleXaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>

  <Style x:Key='Nav' TargetType='RadioButton'>
    <Setter Property='Foreground' Value='{DynamicResource TextFg}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Height' Value='40'/>
    <Setter Property='Margin' Value='0,0,0,5'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='RadioButton'>
        <Grid Background='Transparent'>
          <Border x:Name='hover' Margin='10,0,0,0' CornerRadius='7' Background='{DynamicResource HoverBg}' Opacity='0'/>
          <Border x:Name='bg' Margin='10,0,0,0' CornerRadius='7' Background='{DynamicResource CardBg}' Opacity='0'/>
          <Border x:Name='focus' Margin='10,0,0,0' CornerRadius='7' BorderThickness='1' BorderBrush='{DynamicResource Line}' Visibility='Hidden'/>
          <Border x:Name='bar' Width='3' HorizontalAlignment='Left' Margin='1,5' CornerRadius='2' Background='{DynamicResource Accent}' Opacity='0' RenderTransformOrigin='0.5,0.5'>
            <Border.RenderTransform><ScaleTransform ScaleY='0.2'/></Border.RenderTransform>
          </Border>
          <ContentPresenter x:Name='content' VerticalAlignment='Center' Margin='22,0,6,0'>
            <ContentPresenter.RenderTransform><TranslateTransform/></ContentPresenter.RenderTransform>
          </ContentPresenter>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'>
            <Enter><Fx T='hover' P='Opacity' To='1' Ms='140'/><Fx T='content' P='(UIElement.RenderTransform).(TranslateTransform.X)' To='3' Ms='200'/></Enter>
            <Exit><Fx T='hover' P='Opacity' To='0' Ms='260'/><Fx T='content' P='(UIElement.RenderTransform).(TranslateTransform.X)' To='0' Ms='280'/></Exit>
          </Trigger>
          <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='focus' Property='Visibility' Value='Visible'/></Trigger>
          <Trigger Property='IsChecked' Value='True'>
            <Enter><Fx T='bg' P='Opacity' To='1' Ms='220'/><Fx T='bar' P='Opacity' To='1' Ms='160'/><Fx T='bar' P='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='1' Ms='360' E='Back'/></Enter>
            <Exit><Fx T='bg' P='Opacity' To='0' Ms='240'/><Fx T='bar' P='Opacity' To='0' Ms='200'/><Fx T='bar' P='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='0.2' Ms='220'/></Exit>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style x:Key='Choice' TargetType='RadioButton'>
    <Setter Property='Foreground' Value='{DynamicResource TextFg}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Height' Value='29'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='RadioButton'>
        <Grid Background='Transparent'>
          <Border x:Name='hover' CornerRadius='7' Background='{DynamicResource HoverBg}' Opacity='0'/>
          <Border x:Name='focus' CornerRadius='7' BorderThickness='1' BorderBrush='{DynamicResource Line}' Visibility='Hidden'/>
          <Border x:Name='ring' CornerRadius='7' BorderThickness='1.5' BorderBrush='{DynamicResource Accent}' Opacity='0' RenderTransformOrigin='0.5,0.5'>
            <Border.RenderTransform><ScaleTransform ScaleX='0.96' ScaleY='0.85'/></Border.RenderTransform>
          </Border>
          <ContentPresenter VerticalAlignment='Center' Margin='7.5,0'/>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'>
            <Enter><Fx T='hover' P='Opacity' To='1' Ms='140'/></Enter>
            <Exit><Fx T='hover' P='Opacity' To='0' Ms='260'/></Exit>
          </Trigger>
          <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='focus' Property='Visibility' Value='Visible'/></Trigger>
          <Trigger Property='IsChecked' Value='True'>
            <Enter><Fx T='ring' P='Opacity' To='1' Ms='180'/><Fx T='ring' P='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='1' Ms='340' E='Back'/><Fx T='ring' P='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='1' Ms='340' E='Back'/></Enter>
            <Exit><Fx T='ring' P='Opacity' To='0' Ms='200'/><Fx T='ring' P='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='0.96' Ms='200'/><Fx T='ring' P='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='0.85' Ms='200'/></Exit>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style x:Key='Switch' TargetType='CheckBox'>
    <Setter Property='Foreground' Value='{DynamicResource TextFg}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='MinHeight' Value='32'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='CheckBox'>
        <Grid Background='Transparent'>
          <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>
          <ContentPresenter VerticalAlignment='Center' Margin='0,0,10,0'/>
          <Grid Grid.Column='1' Width='39' Height='21' VerticalAlignment='Center'>
            <Border CornerRadius='10.5' Background='{DynamicResource Line}'/>
            <Border x:Name='on' CornerRadius='10.5' Background='{DynamicResource Accent}' Opacity='0'/>
            <Border x:Name='focus' CornerRadius='10.5' BorderThickness='1.5' BorderBrush='{DynamicResource TextFg}' Opacity='0.6' Visibility='Hidden'/>
            <Ellipse x:Name='knob' Width='15' Height='15' Fill='White' HorizontalAlignment='Left' Margin='3,0' RenderTransformOrigin='0.5,0.5'>
              <Ellipse.RenderTransform><TransformGroup><ScaleTransform/><TranslateTransform/></TransformGroup></Ellipse.RenderTransform>
            </Ellipse>
          </Grid>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'>
            <Enter><Fx T='knob' P='(UIElement.RenderTransform).(TransformGroup.Children)[0].(ScaleTransform.ScaleX)' To='1.12' Ms='160'/><Fx T='knob' P='(UIElement.RenderTransform).(TransformGroup.Children)[0].(ScaleTransform.ScaleY)' To='1.12' Ms='160'/></Enter>
            <Exit><Fx T='knob' P='(UIElement.RenderTransform).(TransformGroup.Children)[0].(ScaleTransform.ScaleX)' To='1' Ms='220'/><Fx T='knob' P='(UIElement.RenderTransform).(TransformGroup.Children)[0].(ScaleTransform.ScaleY)' To='1' Ms='220'/></Exit>
          </Trigger>
          <Trigger Property='IsChecked' Value='True'>
            <Enter><Fx T='on' P='Opacity' To='1' Ms='200'/><Fx T='knob' P='(UIElement.RenderTransform).(TransformGroup.Children)[1].(TranslateTransform.X)' To='18' Ms='320' E='Back'/></Enter>
            <Exit><Fx T='on' P='Opacity' To='0' Ms='220'/><Fx T='knob' P='(UIElement.RenderTransform).(TransformGroup.Children)[1].(TranslateTransform.X)' To='0' Ms='320' E='Back'/></Exit>
          </Trigger>
          <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='focus' Property='Visibility' Value='Visible'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style x:Key='Launch' TargetType='Button'>
    <Setter Property='Foreground' Value='{DynamicResource OnAccent}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FontSize' Value='19'/>
    <Setter Property='Height' Value='48'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='Button'>
        <Grid x:Name='root' RenderTransformOrigin='0.5,0.5'>
          <Grid.RenderTransform><ScaleTransform/></Grid.RenderTransform>
          <Border x:Name='pill' CornerRadius='24' Background='{DynamicResource ButtonBg}'>
            <Border.Effect><DropShadowEffect BlurRadius='18' ShadowDepth='0' Opacity='0.45' Color='#F7A8BE'/></Border.Effect>
          </Border>
          <Border x:Name='shine' CornerRadius='24' Background='White' Opacity='0'/>
          <Border x:Name='focus' CornerRadius='24' BorderThickness='2' BorderBrush='White' Opacity='0.7' Visibility='Hidden'/>
          <Path x:Name='s1' Fill='White' Opacity='0.9' HorizontalAlignment='Left' VerticalAlignment='Center' Margin='18,0,0,0' IsHitTestVisible='False'
                Data='M 4,0 Q 4.6,3.4 8,4 Q 4.6,4.6 4,8 Q 3.4,4.6 0,4 Q 3.4,3.4 4,0 Z M 16,12 Q 16.4,14.1 18.5,14.5 Q 16.4,14.9 16,17 Q 15.6,14.9 13.5,14.5 Q 15.6,14.1 16,12 Z'/>
          <Path x:Name='s2' Fill='White' Opacity='0.9' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,16,0' IsHitTestVisible='False'
                Data='M 14,0 Q 14.8,4.2 19,5 Q 14.8,5.8 14,10 Q 13.2,5.8 9,5 Q 13.2,4.2 14,0 Z M 3,16 Q 3.4,18.6 6,19 Q 3.4,19.4 3,22 Q 2.6,19.4 0,19 Q 2.6,18.6 3,16 Z'/>
          <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'>
            <Enter><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='1.03' Ms='260' E='Back'/><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='1.03' Ms='260' E='Back'/><Fx T='shine' P='Opacity' To='0.12' Ms='200'/><Fx T='pill' P='(UIElement.Effect).(DropShadowEffect.BlurRadius)' To='30' Ms='260'/></Enter>
            <Exit><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='1' Ms='260'/><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='1' Ms='260'/><Fx T='shine' P='Opacity' To='0' Ms='260'/><Fx T='pill' P='(UIElement.Effect).(DropShadowEffect.BlurRadius)' To='18' Ms='260'/></Exit>
          </Trigger>
          <Trigger Property='IsPressed' Value='True'>
            <Enter><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='0.97' Ms='90'/><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='0.97' Ms='90'/></Enter>
            <Exit><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='1.03' Ms='220' E='Back'/><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='1.03' Ms='220' E='Back'/></Exit>
          </Trigger>
          <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='focus' Property='Visibility' Value='Visible'/></Trigger>
          <Trigger Property='IsEnabled' Value='False'><Setter TargetName='root' Property='Opacity' Value='0.55'/></Trigger>
          <Twinkle/>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style TargetType='Button'>
    <Setter Property='Foreground' Value='{DynamicResource TextFg}'/>
    <Setter Property='Background' Value='{DynamicResource HoverBg}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Padding' Value='12,6'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='Button'>
        <Grid x:Name='root' RenderTransformOrigin='0.5,0.5'>
          <Grid.RenderTransform><ScaleTransform/></Grid.RenderTransform>
          <Border CornerRadius='7' Background='{TemplateBinding Background}' BorderThickness='1' BorderBrush='{DynamicResource Line}'/>
          <Border x:Name='glow' CornerRadius='7' BorderThickness='1' BorderBrush='{DynamicResource Accent}' Opacity='0'/>
          <Border x:Name='focus' CornerRadius='7' BorderThickness='1.5' BorderBrush='{DynamicResource Accent}' Visibility='Hidden'/>
          <ContentPresenter Margin='{TemplateBinding Padding}' HorizontalAlignment='Center' VerticalAlignment='Center'/>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'>
            <Enter><Fx T='glow' P='Opacity' To='1' Ms='140'/></Enter>
            <Exit><Fx T='glow' P='Opacity' To='0' Ms='260'/></Exit>
          </Trigger>
          <Trigger Property='IsPressed' Value='True'>
            <Enter><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='0.96' Ms='80'/><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='0.96' Ms='80'/></Enter>
            <Exit><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='1' Ms='240' E='Back'/><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='1' Ms='240' E='Back'/></Exit>
          </Trigger>
          <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='focus' Property='Visibility' Value='Visible'/></Trigger>
          <Trigger Property='IsEnabled' Value='False'><Setter TargetName='root' Property='Opacity' Value='0.45'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style x:Key='Pill' TargetType='RadioButton'>
    <Setter Property='Foreground' Value='{DynamicResource MutedFg}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FontSize' Value='14'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='RadioButton'>
        <Grid>
          <Border x:Name='hover' CornerRadius='17' Background='{DynamicResource HoverBg}' Opacity='0'/>
          <Border x:Name='on' CornerRadius='17' Background='{DynamicResource AccentGrad}' Opacity='0'/>
          <ContentPresenter Margin='16,7' HorizontalAlignment='Center' VerticalAlignment='Center'/>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'>
            <Enter><Fx T='hover' P='Opacity' To='1' Ms='140'/></Enter>
            <Exit><Fx T='hover' P='Opacity' To='0' Ms='240'/></Exit>
          </Trigger>
          <Trigger Property='IsChecked' Value='True'>
            <Setter Property='Foreground' Value='White'/>
            <Enter><Fx T='on' P='Opacity' To='1' Ms='240'/></Enter>
            <Exit><Fx T='on' P='Opacity' To='0' Ms='240'/></Exit>
          </Trigger>
          <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='hover' Property='Opacity' Value='1'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style x:Key='Round' TargetType='Button'>
    <Setter Property='Foreground' Value='{DynamicResource TextFg}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Width' Value='54'/>
    <Setter Property='Height' Value='54'/>
    <Setter Property='FontSize' Value='20'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='Button'>
        <Grid x:Name='root' RenderTransformOrigin='0.5,0.5'>
          <Grid.RenderTransform><ScaleTransform/></Grid.RenderTransform>
          <Ellipse Fill='{TemplateBinding Background}' Stroke='{DynamicResource Line}' StrokeThickness='1.5'/>
          <Ellipse x:Name='ring' Stroke='{DynamicResource Accent}' StrokeThickness='2' Opacity='0'/>
          <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'>
            <Enter><Fx T='ring' P='Opacity' To='1' Ms='140'/><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='1.08' Ms='220' E='Back'/><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='1.08' Ms='220' E='Back'/></Enter>
            <Exit><Fx T='ring' P='Opacity' To='0' Ms='240'/><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='1' Ms='240'/><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='1' Ms='240'/></Exit>
          </Trigger>
          <Trigger Property='IsPressed' Value='True'>
            <Enter><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='0.92' Ms='80'/><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='0.92' Ms='80'/></Enter>
            <Exit><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='1.08' Ms='200' E='Back'/><Fx T='root' P='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='1.08' Ms='200' E='Back'/></Exit>
          </Trigger>
          <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='ring' Property='Opacity' Value='1'/></Trigger>
          <Trigger Property='IsEnabled' Value='False'><Setter TargetName='root' Property='Opacity' Value='0.35'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style x:Key='WindowButton' TargetType='Button'>
    <Setter Property='Foreground' Value='{DynamicResource TextFg}'/>
    <Setter Property='FontFamily' Value='Segoe MDL2 Assets'/>
    <Setter Property='FontSize' Value='10'/>
    <Setter Property='Width' Value='38'/>
    <Setter Property='Height' Value='30'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='Button'>
        <Grid Background='Transparent'>
          <Border x:Name='hover' CornerRadius='5' Background='#33FFFFFF' Opacity='0'/>
          <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'>
            <Enter><Fx T='hover' P='Opacity' To='1' Ms='120'/></Enter>
            <Exit><Fx T='hover' P='Opacity' To='0' Ms='220'/></Exit>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style TargetType='TextBox'>
    <Setter Property='Foreground' Value='{DynamicResource TextFg}'/>
    <Setter Property='CaretBrush' Value='{DynamicResource TextFg}'/>
    <Setter Property='Background' Value='{DynamicResource PanelBg}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='TextBox'>
        <Grid>
          <Border CornerRadius='6' Background='{TemplateBinding Background}' BorderThickness='1' BorderBrush='{DynamicResource Line}'/>
          <Border x:Name='glow' CornerRadius='6' BorderThickness='1' BorderBrush='{DynamicResource Accent}' Opacity='0'/>
          <ScrollViewer x:Name='PART_ContentHost' Margin='6,5'/>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsKeyboardFocused' Value='True'>
            <Enter><Fx T='glow' P='Opacity' To='1' Ms='160'/></Enter>
            <Exit><Fx T='glow' P='Opacity' To='0' Ms='240'/></Exit>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style TargetType='ComboBoxItem'>
    <Setter Property='Foreground' Value='{DynamicResource TextFg}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='ComboBoxItem'>
        <Grid Background='Transparent'>
          <Border x:Name='hover' Background='{DynamicResource HoverBg}' Opacity='0'/>
          <ContentPresenter Margin='10,6'/>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsHighlighted' Value='True'>
            <Enter><Fx T='hover' P='Opacity' To='1' Ms='100'/></Enter>
            <Exit><Fx T='hover' P='Opacity' To='0' Ms='200'/></Exit>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style TargetType='ComboBox'>
    <Setter Property='Foreground' Value='{DynamicResource TextFg}'/>
    <Setter Property='Height' Value='30'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='ComboBox'>
        <Grid>
          <ToggleButton Focusable='False' Cursor='Hand' IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'>
            <ToggleButton.Template>
              <ControlTemplate TargetType='ToggleButton'>
                <Grid>
                  <Border CornerRadius='6' Background='{DynamicResource PanelBg}' BorderThickness='1' BorderBrush='{DynamicResource Line}'/>
                  <Border x:Name='glow' CornerRadius='6' BorderThickness='1' BorderBrush='{DynamicResource Accent}' Opacity='0'/>
                  <TextBlock x:Name='arrow' Text='&#xE70D;' FontFamily='Segoe MDL2 Assets' FontSize='9' Foreground='{DynamicResource MutedFg}' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,9,0' RenderTransformOrigin='0.5,0.5'>
                    <TextBlock.RenderTransform><RotateTransform/></TextBlock.RenderTransform>
                  </TextBlock>
                </Grid>
                <ControlTemplate.Triggers>
                  <Trigger Property='IsMouseOver' Value='True'>
                    <Enter><Fx T='glow' P='Opacity' To='1' Ms='140'/></Enter>
                    <Exit><Fx T='glow' P='Opacity' To='0' Ms='240'/></Exit>
                  </Trigger>
                  <Trigger Property='IsChecked' Value='True'>
                    <Enter><Fx T='arrow' P='(UIElement.RenderTransform).(RotateTransform.Angle)' To='180' Ms='260' E='Back'/></Enter>
                    <Exit><Fx T='arrow' P='(UIElement.RenderTransform).(RotateTransform.Angle)' To='0' Ms='260' E='Back'/></Exit>
                  </Trigger>
                </ControlTemplate.Triggers>
              </ControlTemplate>
            </ToggleButton.Template>
          </ToggleButton>
          <ContentPresenter IsHitTestVisible='False' Content='{TemplateBinding SelectionBoxItem}' Margin='10,0,26,0' VerticalAlignment='Center'/>
          <Popup IsOpen='{TemplateBinding IsDropDownOpen}' Placement='Bottom' AllowsTransparency='True' PopupAnimation='{PopupMotion}'>
            <Border MinWidth='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}' MaxHeight='220' CornerRadius='6' Background='{DynamicResource CardBg}' BorderThickness='1' BorderBrush='{DynamicResource Line}'>
              <ScrollViewer VerticalScrollBarVisibility='Auto'><ItemsPresenter/></ScrollViewer>
            </Border>
          </Popup>
        </Grid>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='8'/>
    <Setter Property='MinWidth' Value='8'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='ScrollBar'>
        <Track x:Name='PART_Track' IsDirectionReversed='True'>
          <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='3' Margin='1,0' Background='{DynamicResource Line}'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
        </Track>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>
</ResourceDictionary>";
    }

    // Code-driven animations. All of them switch off when Windows animations are off.
    public static class Motion
    {
        public static bool Enabled = SystemParameters.ClientAreaAnimation;

        static DoubleAnimation Make(double? from, double to, int ms, int delay, IEasingFunction ease)
        {
            var animation = new DoubleAnimation
            {
                To = to,
                Duration = TimeSpan.FromMilliseconds(ms),
                BeginTime = TimeSpan.FromMilliseconds(delay),
                EasingFunction = ease ?? new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            if (from.HasValue) animation.From = from;
            return animation;
        }

        // Fades an element in while it rises into place.
        public static void Reveal(UIElement element, double rise, int ms, int delay)
        {
            if (!Enabled) return;
            var move = new TranslateTransform(0, rise);
            element.RenderTransform = move;
            element.Opacity = 0;
            element.BeginAnimation(UIElement.OpacityProperty, Make(0, 1, ms, delay, null));
            move.BeginAnimation(TranslateTransform.YProperty, Make(rise, 0, ms + 80, delay, null));
        }

        // Reveals a page one card (or row) at a time.
        public static void Cascade(UIElement body, int delay)
        {
            if (!Enabled) return;
            var panel = body as Panel;
            var border = body as Border;
            if (panel == null && border != null) panel = border.Child as Panel;
            if (panel == null) { Reveal(body, 12, 300, delay); return; }
            if (border != null) Reveal(border, 8, 260, delay);
            int i = 0;
            foreach (UIElement child in panel.Children) Reveal(child, 10, 300, delay + Math.Min(i++, 8) * 45);
        }

        public static void Enter(FrameworkElement element)
        {
            if (!Enabled) return;
            var scale = new ScaleTransform(0.96, 0.96);
            element.RenderTransformOrigin = new Point(0.5, 0.5);
            element.RenderTransform = scale;
            var back = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 };
            element.BeginAnimation(UIElement.OpacityProperty, Make(0, 1, 220, 0, null));
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, Make(0.96, 1, 380, 0, back));
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, Make(0.96, 1, 380, 0, back));
        }

        public static void Exit(FrameworkElement element, Action done)
        {
            if (!Enabled) { done(); return; }
            var scale = element.RenderTransform as ScaleTransform;
            if (scale == null || scale.IsFrozen)
            {
                scale = new ScaleTransform(1, 1);
                element.RenderTransformOrigin = new Point(0.5, 0.5);
                element.RenderTransform = scale;
            }
            var ease = new CubicEase { EasingMode = EasingMode.EaseIn };
            var fade = Make(null, 0, 160, 0, ease);
            fade.Completed += (s, e) => done();
            element.BeginAnimation(UIElement.OpacityProperty, fade);
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, Make(null, 0.97, 160, 0, ease));
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, Make(null, 0.97, 160, 0, ease));
        }

        // Lays a snapshot of the current look over the window and fades it out, so a theme change blends.
        public static void Crossfade(Grid host)
        {
            if (!Enabled || host.ActualWidth < 1) return;
            var dpi = VisualTreeHelper.GetDpi(host);
            var snapshot = new RenderTargetBitmap((int)Math.Ceiling(host.ActualWidth * dpi.DpiScaleX), (int)Math.Ceiling(host.ActualHeight * dpi.DpiScaleY),
                dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
            snapshot.Render(host);
            var image = new Image { Source = snapshot, Stretch = Stretch.None, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            Panel.SetZIndex(image, 100);
            host.Children.Add(image);
            var fade = Make(1, 0, 340, 0, null);
            fade.Completed += (s, e) => host.Children.Remove(image);
            image.BeginAnimation(UIElement.OpacityProperty, fade);
        }
    }

    public static class Art
    {
        // One blossom petal with a notched tip, pointing up from (0,0).
        const string BlossomPetal = "M 0,0 C -9,-6 -19,-20 -14,-31 C -11,-37 -6,-38 -4,-37 L 0,-32 L 4,-37 C 6,-38 11,-37 14,-31 C 19,-20 9,-6 0,0 Z";
        const string LoosePetal = "M 0,6 C 2,-2 10,-6 18,-2 L 15,1 L 19,4 C 14,12 4,13 0,6 Z";

        public static DrawingGroup Blossom(Brush petals, Brush center)
        {
            var group = new DrawingGroup();
            var petal = Geometry.Parse(BlossomPetal);
            for (int i = 0; i < 5; i++)
            {
                var g = new DrawingGroup { Transform = new RotateTransform(i * 72) };
                g.Children.Add(new GeometryDrawing(petals, null, petal));
                group.Children.Add(g);
            }
            for (int i = 0; i < 5; i++)
            {
                var a = (i * 72 + 36) * Math.PI / 180;
                var tip = new Point(Math.Sin(a) * 13, -Math.Cos(a) * 13);
                group.Children.Add(new GeometryDrawing(null, new Pen(center, 1.6), new LineGeometry(new Point(0, 0), tip)));
                group.Children.Add(new GeometryDrawing(center, null, new EllipseGeometry(tip, 2.4, 2.4)));
            }
            group.Children.Add(new GeometryDrawing(center, null, new EllipseGeometry(new Point(0, 0), 4, 4)));
            return group;
        }

        public static Image Logo(double size)
        {
            var drawing = Blossom(new SolidColorBrush(Theme.Hex("#F7A8BE")), new SolidColorBrush(Theme.Hex("#4A2231")));
            return new Image { Source = new DrawingImage(drawing), Width = size, Height = size };
        }

        public static BitmapSource Render(Drawing drawing, int size, Rect where)
        {
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
                dc.DrawImage(new DrawingImage(drawing), where);
            var target = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            target.Render(visual);
            return target;
        }

        public static void Petals(Canvas canvas, bool animate)
        {
            canvas.Children.Clear();
            var random = new Random(7);
            // x, y, scale, angle: placed like the petals in the design picture
            var spots = new[]
            {
                new[] { 318.0, 14, 1.2, 40 }, new[] { 465.0, 40, 1.35, -25 }, new[] { 293.0, 84, 1.25, -15 }, new[] { 421.0, 86, 0.7, 30 },
                new[] { 590.0, 50, 0.65, -30 }, new[] { 662.0, 36, 1.5, -20 }, new[] { 696.0, 68, 0.5, 15 }, new[] { 360.0, 106, 1.0, 5 },
                new[] { 760.0, 96, 2.1, 55 }, new[] { 530.0, 112, 1.8, -40 }, new[] { 600.0, 10, 2.4, 20 }
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var s = spots[i];
                var rotate = new RotateTransform(s[3], 9, 4);
                var move = new TranslateTransform();
                var transforms = new TransformGroup();
                transforms.Children.Add(new ScaleTransform(s[2], s[2]));
                transforms.Children.Add(rotate);
                transforms.Children.Add(move);
                var path = new Path { Data = Geometry.Parse(LoosePetal), Fill = new SolidColorBrush(Theme.Hex("#F9B7CB")), RenderTransform = transforms, Opacity = s[2] > 1.6 ? 0.35 : 0.85 };
                if (s[2] > 1.6) path.Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 7 };
                Canvas.SetLeft(path, s[0]); Canvas.SetTop(path, s[1]);
                canvas.Children.Add(path);
                if (!animate) continue;
                var time = TimeSpan.FromSeconds(5 + random.NextDouble() * 5);
                move.BeginAnimation(TranslateTransform.YProperty, Loop(-6, 14, time));
                move.BeginAnimation(TranslateTransform.XProperty, Loop(4, -10, TimeSpan.FromSeconds(time.TotalSeconds * 1.4)));
                rotate.BeginAnimation(RotateTransform.AngleProperty, Loop(s[3] - 20, s[3] + 25, TimeSpan.FromSeconds(time.TotalSeconds * 1.2)));
            }
        }

        static DoubleAnimation Loop(double from, double to, TimeSpan time)
        {
            var animation = new DoubleAnimation(from, to, new Duration(time))
            { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
            Timeline.SetDesiredFrameRate(animation, 60);
            return animation;
        }

    }
}
