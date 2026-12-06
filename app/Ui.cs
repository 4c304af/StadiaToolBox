// StadiaToolBox - SPDX-License-Identifier: GPL-3.0
// Copyright (C) 2026 StadiaToolBox contributors
// Portions based on minysito/StadiaLink (GPL-3.0).

using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Media.Animation;

// Material Design 3 surface + component tokens for the Stadia green scheme.
// Names kept stable (Background/Panel/Inset/Line/Text/Muted/Lime/Coral) so the
// rest of the app does not change; values follow the MD3 dark tonal palette.
namespace StadiaStudio {
    public static class Ui {
        public static Color Color(string value){return (Color)ColorConverter.ConvertFromString(value);}
        public static SolidColorBrush Brush(string value){SolidColorBrush b=new SolidColorBrush(Color(value));b.Freeze();return b;}

        // MD3 roles (dark scheme).
        public static readonly Brush Background=Brush("#111410");      // surface
        public static readonly Brush Panel=Brush("#1D201B");           // surface-container
        public static readonly Brush Inset=Brush("#191C17");           // surface-container-low
        public static readonly Brush Line=Brush("#43483E");            // outline-variant
        public static readonly Brush Text=Brush("#E2E3DA");            // on-surface
        public static readonly Brush Muted=Brush("#C3C8B9");           // on-surface-variant
        public static readonly Brush Lime=Brush("#B8E986");            // primary
        public static readonly Brush Coral=Brush("#FFB4AB");           // error
        public static readonly Brush OnPrimary=Brush("#1A3300");       // on-primary
        public static readonly Brush PrimaryContainer=Brush("#3A5400");// primary-container
        public static readonly Brush OnPrimaryContainer=Brush("#D0F0A0");
        public static readonly Brush SurfaceHigh=Brush("#272A24");     // surface-container-high
        public static readonly Brush Outline=Brush("#8D9285");         // outline
        public static readonly Brush SecondaryContainer=Brush("#374A37");
        public static readonly Brush OnSecondaryContainer=Brush("#D4E8CC");

        public static TextBlock T(string text,double size,Brush color=null,bool bold=false) {
            TextBlock block=new TextBlock{Text=I18n.T(text),FontSize=size,Foreground=color??Text,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap};I18n.Remember(block,text);return block;
        }
        // MD3 filled card: 12dp corners, surface-container, no hard border.
        public static Border Card(UIElement child,int padding=24) {
            Border card=new Border{Background=Panel,CornerRadius=new CornerRadius(12),Padding=new Thickness(padding),Child=child};
            card.MouseEnter+=(s,e)=>{if(SystemParameters.ClientAreaAnimation){SolidColorBrush b=new SolidColorBrush(Color("#1D201B"));card.Background=b;b.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(Color("#272A24"),TimeSpan.FromMilliseconds(150)));}};
            card.MouseLeave+=(s,e)=>{if(SystemParameters.ClientAreaAnimation){SolidColorBrush b=new SolidColorBrush(Color("#272A24"));card.Background=b;b.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(Color("#1D201B"),TimeSpan.FromMilliseconds(180)));}};
            return card;
        }
        public static void Enter(FrameworkElement view) {
            if(!SystemParameters.ClientAreaAnimation)return;
            TranslateTransform shift=new TranslateTransform();view.RenderTransform=shift;
            view.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.35,1,TimeSpan.FromMilliseconds(160)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
            shift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(6,0,TimeSpan.FromMilliseconds(180)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
        }
        // MD3 button: accent = filled (primary), default = outlined (outline border).
        public static Button Button(string label,Action click,bool accent=false) {
            Button b=new Button{Content=I18n.T(label),MinHeight=40,Padding=new Thickness(24,10,24,10),
                Background=accent?Lime:Brushes.Transparent,
                Foreground=accent?OnPrimary:Lime,
                BorderBrush=accent?Brushes.Transparent:Line,
                BorderThickness=accent?new Thickness(0):new Thickness(1),
                FontSize=14,FontWeight=FontWeights.Medium,Cursor=System.Windows.Input.Cursors.Hand};
            ScaleTransform scale=new ScaleTransform(1,1);b.RenderTransform=scale;b.RenderTransformOrigin=new Point(.5,.5);
            b.PreviewMouseLeftButtonDown+=(s,e)=>{if(!SystemParameters.ClientAreaAnimation)return;scale.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(.97,TimeSpan.FromMilliseconds(70)));scale.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(.97,TimeSpan.FromMilliseconds(70)));};
            b.PreviewMouseLeftButtonUp+=(s,e)=>Release(scale);b.MouseLeave+=(s,e)=>Release(scale);
            I18n.Remember(b,label);b.Click+=(s,e)=>click();return b;
        }
        static void Release(ScaleTransform scale){if(!SystemParameters.ClientAreaAnimation){scale.BeginAnimation(ScaleTransform.ScaleXProperty,null);scale.BeginAnimation(ScaleTransform.ScaleYProperty,null);scale.ScaleX=scale.ScaleY=1;return;}scale.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(1,TimeSpan.FromMilliseconds(120)));scale.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(1,TimeSpan.FromMilliseconds(120)));}
        public static void Styles(ResourceDictionary resources) {
            const string xaml=@"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
<Style TargetType='Button'><Setter Property='BorderThickness' Value='1'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border x:Name='B' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='20' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='Opacity' Value='.88'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='B' Property='Opacity' Value='.38'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='B' Property='BorderBrush' Value='#B8E986'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='ComboBox'><Setter Property='Foreground' Value='#E2E3DA'/><Setter Property='Background' Value='#191C17'/><Setter Property='BorderBrush' Value='#43483E'/><Setter Property='Padding' Value='12,8'/><Setter Property='MinHeight' Value='40'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBox'><Grid><ToggleButton x:Name='Toggle' IsChecked='{Binding IsDropDownOpen,RelativeSource={RelativeSource TemplatedParent},Mode=TwoWay}' Focusable='False' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' Foreground='{TemplateBinding Foreground}'><ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='8'><TextBlock Text='⌄' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,12,0' Foreground='#C3C8B9'/></Border></ControlTemplate></ToggleButton.Template></ToggleButton><ContentPresenter Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}' Margin='12,8,30,8' IsHitTestVisible='False' VerticalAlignment='Center'/><Popup x:Name='PART_Popup' IsOpen='{TemplateBinding IsDropDownOpen}' Placement='Bottom' AllowsTransparency='True' Focusable='False'><Border Background='#272A24' BorderBrush='#43483E' BorderThickness='1' CornerRadius='12' Padding='4' MinWidth='{Binding ActualWidth,RelativeSource={RelativeSource TemplatedParent}}'><ScrollViewer MaxHeight='320'><ItemsPresenter/></ScrollViewer></Border></Popup></Grid></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='ComboBoxItem'><Setter Property='Foreground' Value='#E2E3DA'/><Setter Property='Padding' Value='10,8'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBoxItem'><Border x:Name='B' Padding='{TemplateBinding Padding}' CornerRadius='8'><ContentPresenter/></Border><ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='B' Property='Background' Value='#374A37'/></Trigger><Trigger Property='IsSelected' Value='True'><Setter TargetName='B' Property='Background' Value='#374A37'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='TextBox'><Setter Property='Background' Value='#191C17'/><Setter Property='Foreground' Value='#E2E3DA'/><Setter Property='BorderBrush' Value='#43483E'/><Setter Property='CaretBrush' Value='#B8E986'/><Setter Property='Padding' Value='12,10'/><Setter Property='FontSize' Value='14'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'><Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='8' Padding='{TemplateBinding Padding}'><ScrollViewer x:Name='PART_ContentHost'/></Border></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='Slider'><Setter Property='IsMoveToPointEnabled' Value='True'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'><Grid Height='24' Background='Transparent'><Track x:Name='PART_Track' Minimum='{TemplateBinding Minimum}' Maximum='{TemplateBinding Maximum}' Value='{TemplateBinding Value}'><Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge' Focusable='False'><RepeatButton.Template><ControlTemplate><Border Height='4' CornerRadius='2' Background='#B8E986'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton><Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Focusable='False'><RepeatButton.Template><ControlTemplate><Border Height='4' CornerRadius='2' Background='#43483E'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.IncreaseRepeatButton><Track.Thumb><Thumb Width='20' Height='20' Cursor='Hand'><Thumb.Template><ControlTemplate><Ellipse Fill='#B8E986' Stroke='#111410' StrokeThickness='2'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='CheckBox'><Setter Property='Foreground' Value='#E2E3DA'/><Setter Property='Margin' Value='0,10,0,0'/><Setter Property='FontSize' Value='13'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'><StackPanel Orientation='Horizontal'><Border x:Name='Box' Width='18' Height='18' Background='Transparent' BorderBrush='#8D9285' BorderThickness='2' CornerRadius='2'><TextBlock x:Name='Tick' Text='✓' Visibility='Collapsed' Foreground='#1A3300' HorizontalAlignment='Center' VerticalAlignment='Center' FontWeight='Bold'/></Border><ContentPresenter Margin='10,0,0,0' VerticalAlignment='Center'/></StackPanel><ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='Box' Property='Background' Value='#B8E986'/><Setter TargetName='Box' Property='BorderBrush' Value='#B8E986'/><Setter TargetName='Tick' Property='Visibility' Value='Visible'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Box' Property='BorderBrush' Value='#B8E986'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='ScrollBar'><Setter Property='Width' Value='12'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Grid Background='Transparent' Margin='2,4'><Track x:Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical' Minimum='{TemplateBinding Minimum}' Maximum='{TemplateBinding Maximum}' Value='{TemplateBinding Value}' ViewportSize='{TemplateBinding ViewportSize}'><Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Focusable='False'><RepeatButton.Template><ControlTemplate><Border Background='Transparent'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton><Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Focusable='False'><RepeatButton.Template><ControlTemplate><Border Background='Transparent'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.IncreaseRepeatButton><Track.Thumb><Thumb MinHeight='28' Background='#43483E'><Thumb.Template><ControlTemplate TargetType='Thumb'><Border x:Name='Grip' Background='{TemplateBinding Background}' CornerRadius='5' Margin='1,0'/><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Grip' Property='Background' Value='#8D9285'/></Trigger><Trigger Property='IsDragging' Value='True'><Setter TargetName='Grip' Property='Background' Value='#B8E986'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='ScrollViewer'><Setter Property='Padding' Value='0,0,10,0'/><Setter Property='VerticalScrollBarVisibility' Value='Auto'/><Setter Property='HorizontalScrollBarVisibility' Value='Disabled'/></Style>
</ResourceDictionary>";
            resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(xaml));
        }
        public static FrameworkElement Gap(int pixels){return new Border{Height=pixels};}
        public static FrameworkElement Logo(double size){
            Canvas c=new Canvas{Width=64,Height=64};Brush ink=new LinearGradientBrush(Color("#B8E986"),Color("#66D9CB"),45);
            // Toolbox outline with two stick dots: the StadiaToolBox mark.
            c.Children.Add(new System.Windows.Shapes.Rectangle{Width=50,Height=50,RadiusX=10,RadiusY=10,Stroke=ink,StrokeThickness=5,Margin=new Thickness(7,7,0,0)});
            c.Children.Add(new System.Windows.Shapes.Ellipse{Width=10,Height=10,Fill=ink,Margin=new Thickness(20,22,0,0)});
            c.Children.Add(new System.Windows.Shapes.Ellipse{Width=10,Height=10,Fill=ink,Margin=new Thickness(34,32,0,0)});
            c.Children.Add(new System.Windows.Shapes.Line{X1=25,Y1=27,X2=39,Y2=37,Stroke=ink,StrokeThickness=3,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
            return new Viewbox{Width=size,Height=size,Child=c,HorizontalAlignment=HorizontalAlignment.Left};
        }
    }
}
