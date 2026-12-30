using System;
// MeuDia-Update-v1
using System.IO;
using System.Windows.Media.Imaging;
using Screen=System.Windows.Forms.Screen;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
public class Job {
 public string title,done="",client="",category="",subcategory=""; public int stage;
 public bool daily;
 public decimal price;
}
public class Rate { public string project,section; public decimal amount; }
// A null section identifies the project header. Empty names are valid for unassigned tasks.
public class FoldPreference { public string project,section; public bool closed; }
public class MonitorDim { public string id; public int level; public bool enabled; }
public class TaskGroup {public string task,group;}
public class SectionOrderData {public string task; public List<string> names=new List<string>();}
public class Data {
 public string holoA="#A6FF42",holoB="#0AF3AD";public double holoAngle=0;
 public bool customOrder;
 public List<SectionOrderData> sectionOrders=new List<SectionOrderData>();
 public List<TaskGroup> grouping=new List<TaskGroup>();
 public List<string> completedTasks=new List<string>();
 public List<MonitorDim> monitors=new List<MonitorDim>();
 public int desktopDim=14,shadow=75;
 public bool dockEnabled=true;
 public List<string> dockApps;
 public string dockScreen="";
 public string background="lightGlass";
 public List<FoldPreference> folds=new List<FoldPreference>();
 public List<Rate> rates=new List<Rate>();
 public List<string> clients=new List<string>(), categories=new List<string>(); public bool migrated;
 public List<Job> jobs=new List<Job>();
 public string notes="",currency="BRL"; public double panelW,panelH;
 public double x=-1,y=-1; public string screen="";
}
class Dia {
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int n);
 [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int n,int v);
 static string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MeuDia","dia.json");
 JavaScriptSerializer json=new JavaScriptSerializer();
 Data d=new Data();
 CultureInfo br=new CultureInfo("pt-BR");
 StackPanel root=new StackPanel(),body=new StackPanel(),list=new StackPanel();
 TextBox name=new TextBox(),price=new TextBox(),notes=new TextBox();
 CheckBox daily=new CheckBox{Content="Todo dia",VerticalAlignment=VerticalAlignment.Center};
 TextBlock summary=new TextBlock(),date=new TextBlock(),status=new TextBlock{Foreground=Ink("#FF829B")};
 DispatcherTimer saveTimer=new DispatcherTimer(),clock=new DispatcherTimer();
 string day="";
 SolidColorBrush green=new SolidColorBrush(Color.FromRgb(247,248,250));
 // WPF templates are immutable after their first use. Share one per shape.
 readonly Dictionary<double,ControlTemplate> buttonShapes=new Dictionary<double,ControlTemplate>();
 ControlTemplate ButtonShape(double radius){
 ControlTemplate template;
 if(buttonShapes.TryGetValue(radius,out template))return template;
 var frame=new FrameworkElementFactory(typeof(Border));frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));frame.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));frame.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
 var presenter=new FrameworkElementFactory(typeof(ContentPresenter));presenter.SetValue(ContentPresenter.ContentProperty,new TemplateBindingExtension(ContentControl.ContentProperty));presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty,new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));presenter.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);frame.AppendChild(presenter);
 var layers=new FrameworkElementFactory(typeof(Grid));layers.AppendChild(frame);
 var sheen=new FrameworkElementFactory(typeof(Border),"Sheen");
 sheen.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));
 sheen.SetValue(UIElement.IsHitTestVisibleProperty,false);
 sheen.SetValue(UIElement.OpacityProperty,0.0);
 sheen.SetValue(Border.BackgroundProperty,reflection);
 layers.AppendChild(sheen);
 template=new ControlTemplate(typeof(Button)){VisualTree=layers};
 buttonShapes.Add(radius,template);return template;
 }
 Button Btn(string t,Action a,bool main=false,double radius=18){
 var b=new AnimatedButton{Content=t,Padding=new Thickness(9,5,9,5),BorderThickness=new Thickness(0),Background=main?green:Ink("#13FFFFFF"),Foreground=main?Ink("#081F1B"):green,Cursor=System.Windows.Input.Cursors.Hand};
 b.Template=ButtonShape(radius);
 b.Margin=new Thickness(2,0,0,0);Motion(b);
 b.Click+=delegate{a();};return b;
 }
 DockPanel Row(Panel p,UIElement last,params UIElement[] right){
 var r=new DockPanel{Margin=new Thickness(0,4,0,4)};
 foreach(var el in right){DockPanel.SetDock(el,Dock.Right);r.Children.Add(el);}
 r.Children.Add(last);p.Children.Add(r);return r;
 }
 static readonly string[] codes={"BRL","USD","EUR","GBP","CAD","AUD","MXN","ARS","CHF","JPY"};
 static readonly string[] regions={"pt-BR","en-US","pt-PT","en-GB","en-CA","en-AU","es-MX","es-AR","de-CH","ja-JP"};
 static readonly string[] symbols={"R$","US$","€","£","CA$","AU$","MX$","AR$","CHF","¥"};
 int CurrencyIndex(){return Math.Max(0,Array.IndexOf(codes,d.currency));}
 CultureInfo CurrencyCulture(){return CultureInfo.GetCultureInfo(regions[CurrencyIndex()]);}
 string Cash(decimal amount){
 int i=CurrencyIndex();return symbols[i]+"\u00A0"+amount.ToString(i==9&&amount==decimal.Truncate(amount)?"N0":"N2",CurrencyCulture());
 }
 static ContextMenu AnimatedMenu(){
 var menu=new ContextMenu();
 menu.Opened+=delegate{if(SystemParameters.ClientAreaAnimation){
 var fade=Ease(1,160);fade.From=.2;fade.FillBehavior=FillBehavior.Stop;
 menu.BeginAnimation(UIElement.OpacityProperty,fade);
 }};
 return menu;
 }
 static readonly string[] finishes={"lightGlass","glass","graphite","black"};
 static readonly string[] finishNames={"Vidro leve","Vidro original","Grafite","Preto fosco"};
 bool UsesWallpaper(){return d.background=="lightGlass"||d.background=="glass";}
 Brush PanelTint(){
 switch(d.background){
 case "black":return Ink("#0C0C0D");
 case "graphite":return Ink("#1B1C20");
 case "glass":return new LinearGradientBrush(Color.FromArgb(178,15,17,23),Color.FromArgb(211,9,10,15),55);
 default:return new LinearGradientBrush(Color.FromArgb(222,2,9,12),Color.FromArgb(238,2,5,10),70);
 }
 }
 void BackgroundMenu(ContextMenu menu){
 var choose=new MenuItem{Header="Fundo"};
 for(int i=0;i<finishes.Length;i++){
 string key=finishes[i];
 var option=new MenuItem{Header=finishNames[i],IsChecked=key==d.background};
 option.Click+=delegate{
 if(d.background==key)return;
 d.background=key;
 foreach(MenuItem entry in choose.Items)entry.IsChecked=entry==option;
 surface.Background=PanelTint();
 backdropBrush=null;frostCache.Clear();
 if(glass!=null){glass.Background=null;Frost();}
 Save();
 };
 choose.Items.Add(option);
 }
 menu.Items.Insert(2,choose);
 }
 void CurrencyMenu(ContextMenu menu){
 var choose=new MenuItem{Header="Moeda · "+codes[CurrencyIndex()]};
 choose.ToolTip="Mantém os valores cadastrados, sem conversão de câmbio.";
 for(int i=0;i<codes.Length;i++){
 int k=i;var opt=new MenuItem{Header=codes[k]+"   "+symbols[k],IsChecked=k==CurrencyIndex(),ToolTip=choose.ToolTip};
 opt.Click+=delegate{
 d.currency=codes[k];choose.Header="Moeda · "+d.currency;
 foreach(MenuItem option in choose.Items)option.IsChecked=option==opt;
 Save();Render();
 };
 choose.Items.Add(opt);}
 menu.Items.Insert(1,choose);
 }
 void Save(){
 saveTimer.Stop();
 try{
 d.notes=notes.Text;var mon=Screen.FromPoint(new System.Drawing.Point(x+width/2,y+height/2));d.screen=mon.DeviceName;d.x=x-mon.WorkingArea.Left;d.y=y-mon.WorkingArea.Top;
 File.WriteAllText(file+".tmp",json.Serialize(d));
 if(File.Exists(file))File.Replace(file+".tmp",file,file+".bak");else File.Move(file+".tmp",file);
 status.Text="";
 }catch(Exception){status.Foreground=Ink("#FF829B");status.Text="Erro ao salvar. Verifique o espaço em disco.";}
 }
 static readonly Dictionary<string,Brush> palette=new Dictionary<string,Brush>();
 static Brush Ink(string hex){
 Brush brush;
 if(!palette.TryGetValue(hex,out brush)){
 brush=(Brush)new BrushConverter().ConvertFromString(hex);brush.Freeze();palette.Add(hex,brush);
 }
 return brush;
 }
 Brush purple=laser,muted=Ink("#A9BCBE");
 string[] colors={"#7DF4DA","#C5A7FF","#FF88B0","#89C4FF","#F9C978"};
 TextBlock percent=new TextBlock(),money=new TextBlock();
 HashSet<string> folded=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 Button add;
 StackPanel tools=new StackPanel();
 StackPanel notesArea=new StackPanel();
 Border searchBox;
  bool showNotes;
 Button filters;
 Border selector=new Border{Background=Ink("#9988FF"),CornerRadius=new CornerRadius(2),Height=3,Width=84,VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Left,IsHitTestVisible=false};
 TranslateTransform slide=new TranslateTransform();
 double slideTarget;
 void Shift(){
 for(int i=0;i<tabs.Children.Count;i++)((Button)tabs.Children[i]).Foreground=i==tab?green:muted;
 double destination=tab*84;
 if(destination==slideTarget)return;slideTarget=destination;
 slide.BeginAnimation(TranslateTransform.XProperty,Settle(destination,255));
 }
 Button Icon(string glyph,string tip,Action click){
 var b=Btn(glyph,click);b.FontFamily=new FontFamily("Segoe MDL2 Assets");b.FontSize=14;b.ToolTip=tip;b.Width=30;b.Height=30;b.Padding=new Thickness(0);b.Background=Brushes.Transparent;b.Foreground=muted;System.Windows.Automation.AutomationProperties.SetName(b,tip);return b;
 }
 void Field(Panel parent,string caption,FrameworkElement input){
 var l=Label(caption,12,muted,true);l.Margin=new Thickness(1,9,0,4);parent.Children.Add(l);
 var field=Tile(input,Ink("#131518"),11,4);field.BorderThickness=new Thickness(1);parent.Children.Add(field);
 var rim=new SolidColorBrush(Color.FromRgb(72,75,82));field.BorderBrush=rim;
 field.IsKeyboardFocusWithinChanged+=delegate{
 var target=field.IsKeyboardFocusWithin?((SolidColorBrush)purple).Color:Color.FromRgb(72,75,82);
 rim.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(target,TimeSpan.FromMilliseconds(SystemParameters.ClientAreaAnimation?185:0)));
 };
 System.Windows.Automation.AutomationProperties.SetName(input,caption);
 }
 ComboBox category,sub;
 string selectedCat=null,selectedSub=null;
 DockPanel categoryBar=new DockPanel{Margin=new Thickness(0,6,0,0)};
 static bool Same(string a,string b){return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
 readonly HashSet<string> hiddenSections=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 string SectionKey(string project,string part){return project.Length+"#"+project+part;}
 Rate DefaultRate(string project,string part){
 return d.rates.Find(r=>Same(r.project,project)&&Same(r.section,part));
 }
 CheckBox shared,forget;
 TextBlock scope;
 string suggested;
 void RefreshPrice(){
 string project=category.Text.Trim(),part=sub.Text.Trim();
 bool valid=project!=""&&part!="";
 Rate rate=valid?DefaultRate(project,part):null;
 shared.IsChecked=forget.IsChecked=false;
 shared.Visibility=valid?Visibility.Visible:Visibility.Collapsed;
 forget.Visibility=rate!=null?Visibility.Visible:Visibility.Collapsed;
 forget.Content=rate==null?"":"Remover o padrão de "+Cash(rate.amount)+" para novas tarefas";
 if(editing==null){
 if(suggested!=null&&price.Text==suggested)price.Clear();
 suggested=null;
 if(rate!=null&&price.Text==""){suggested=rate.amount.ToString("0.00",CurrencyCulture());price.Text=suggested;}
 }
 scope.Visibility=Visibility.Collapsed;
 }
 void PriceControls(Panel form){
 shared=new CheckBox{Content="Mesmo preço em todos os itens da subtarefa",Foreground=green,FontSize=13,Margin=new Thickness(2,13,0,0)};
 forget=new CheckBox{Foreground=muted,FontSize=12,Margin=new Thickness(2,9,0,0)};
 scope=Label("",12,purple);scope.TextWrapping=TextWrapping.Wrap;scope.Margin=new Thickness(22,5,0,0);
 form.Children.Add(shared);form.Children.Add(scope);form.Children.Add(forget);
 shared.Checked+=delegate{
 int n=Peers(category.Text.Trim(),sub.Text.Trim()).Count;
 scope.Text=n==0?"Novas tarefas também usarão esse preço.":"Ao salvar, altera mais "+n+(n==1?" tarefa":" tarefas")+" e define o preço das próximas.";
 scope.Visibility=Visibility.Visible;Rise(scope);forget.IsChecked=false;forget.Visibility=Visibility.Collapsed;
 };
 shared.Unchecked+=delegate{scope.Visibility=Visibility.Collapsed;forget.Visibility=DefaultRate(category.Text.Trim(),sub.Text.Trim())==null?Visibility.Collapsed:Visibility.Visible;};
 var prop=System.ComponentModel.DependencyPropertyDescriptor.FromProperty(ComboBox.TextProperty,typeof(ComboBox));
 var a=category;var b=sub;EventHandler change=delegate{RefreshPrice();};
 prop.AddValueChanged(a,change);prop.AddValueChanged(b,change);
 releaseCategory+=delegate{prop.RemoveValueChanged(a,change);prop.RemoveValueChanged(b,change);};
 suggested=null;RefreshPrice();
 }
 List<Job> Peers(string project,string part){return d.jobs.FindAll(k=>k!=editing&&Same(k.category,project)&&Same(k.subcategory,part));}
 void SetRate(string project,string part,decimal value){
 if(project==""||part=="")throw new InvalidOperationException();
 d.rates.RemoveAll(r=>Same(r.project,project)&&Same(r.section,part));
 d.rates.Add(new Rate{project=project,section=part,amount=value});
 foreach(Job t in Peers(project,part))t.price=value;
 }
 void Migrate(){
 if(Array.IndexOf(shadowSteps,d.shadow)<0)d.shadow=75;
 if(d.desktopDim<0||d.desktopDim>100)d.desktopDim=14;
 if(d.sectionOrders==null)d.sectionOrders=new List<SectionOrderData>();
 if(d.grouping==null)d.grouping=new List<TaskGroup>();
 if(d.completedTasks==null)d.completedTasks=new List<string>();
 if(d.monitors==null)d.monitors=new List<MonitorDim>();
 if(Array.IndexOf(finishes,d.background)<0)d.background=finishes[0];
 if(d.folds==null)d.folds=new List<FoldPreference>();
 if(d.rates==null)d.rates=new List<Rate>();
 if(d.categories==null)d.categories=new List<string>();
 if(!d.migrated){
 if(d.clients!=null)foreach(string c in d.clients)if(!String.IsNullOrWhiteSpace(c)&&!d.categories.Exists(k=>Same(c,k)))d.categories.Add(c);
 foreach(Job j in d.jobs)if(String.IsNullOrWhiteSpace(j.category))j.category=j.client??"";
 d.migrated=true;}
 d.categories=Values(null);Compact();
 }
 void SetFold(string project,string section,bool closed){
 var set=section==null?folded:hiddenSections;
 string key=section==null?project:SectionKey(project,section);
 if(closed)set.Add(key);else set.Remove(key);
 }
 void Remember(string project,string section,bool closed){
 var pref=d.folds.Find(f=>Same(f.project,project)&&Same(f.section,section));
 if(pref==null){pref=new FoldPreference{project=project,section=section};d.folds.Add(pref);}
 pref.closed=closed;
 SetFold(project,section,closed);
 }
 void Compact(){
 folded.Clear();hiddenSections.Clear();
 var sections=new Dictionary<string,HashSet<string>>(StringComparer.OrdinalIgnoreCase);
 foreach(string group in d.categories)sections[group]=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 foreach(Job job in d.jobs){
 string group=job.category??"";
 HashSet<string> names;
 if(!sections.TryGetValue(group,out names))sections[group]=names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 names.Add(job.subcategory??"");
 }
 // Use the old automatic defaults only for groups never seen before.
 var projects=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
 var parts=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
 foreach(var pref in d.folds){
 if(pref==null||pref.project==null)continue;
 if(pref.section==null)projects[pref.project]=pref.closed;
 else parts[SectionKey(pref.project,pref.section)]=pref.closed;
 }
 var layout=new List<FoldPreference>();
 foreach(var pair in sections){
 string project=pair.Key;
 bool closed;
 if(!projects.TryGetValue(project,out closed))closed=project!=""&&d.categories.Count>3;
 layout.Add(new FoldPreference{project=project,closed=closed});
 SetFold(project,null,closed);
 foreach(string section in pair.Value){
 if(!parts.TryGetValue(SectionKey(project,section),out closed))closed=pair.Value.Count>3;
 layout.Add(new FoldPreference{project=project,section=section,closed=closed});
 SetFold(project,section,closed);
 }
 }
 d.folds=layout;
 // Selecting a filter reveals its target without changing the saved layout.
 if(selectedCat!=null)folded.Remove(selectedCat);
 if(selectedCat!=null&&selectedSub!=null)hiddenSections.Remove(SectionKey(selectedCat,selectedSub));
 }
 List<string> Values(string parent){
 var values=parent==null?new List<string>(d.categories):new List<string>();var seen=new HashSet<string>(values,StringComparer.OrdinalIgnoreCase);
 foreach(Job j in d.jobs){
 if(parent!=null&&!Same(j.category,parent))continue;
 string v=parent==null?j.category:j.subcategory;
 if(!String.IsNullOrEmpty(v)&&seen.Add(v))values.Add(v);
 }
 if(parent!=null)foreach(Rate r in d.rates)if(Same(r.project,parent)&&seen.Add(r.section))values.Add(r.section);
 if(parent!=null||!d.customOrder)values.Sort(StringComparer.CurrentCultureIgnoreCase);return values;
 }
 bool Match(Job j){return (selectedCat==null||Same(j.category??"",selectedCat))&&(selectedSub==null||Same(j.subcategory??"",selectedSub));}
 ComboBox Entry(){
 var combo=new ComboBox{Height=32,Foreground=Brushes.White,IsEditable=true,IsTextSearchEnabled=false,ToolTip="Escolha uma opção ou digite um nome. Apague o texto para remover."};
 combo.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"<ControlTemplate xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" TargetType=""ComboBox"">
<Grid><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width=""28""/></Grid.ColumnDefinitions>
<TextBox x:Name=""PART_EditableTextBox"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" VerticalContentAlignment=""Center"" Foreground=""White"" CaretBrush=""#70F8D6"" Background=""Transparent"" BorderThickness=""0"" Padding=""5,0""/>
<ToggleButton Grid.Column=""1"" Focusable=""False"" IsChecked=""{Binding IsDropDownOpen,RelativeSource={RelativeSource TemplatedParent},Mode=TwoWay}""><ToggleButton.Template><ControlTemplate TargetType=""ToggleButton""><Border Background=""Transparent""><Path Stroke=""#70F8D6"" StrokeThickness=""1.5"" HorizontalAlignment=""Center"" VerticalAlignment=""Center"" Data=""M 0 0 L 5 5 L 10 0""/></Border></ControlTemplate></ToggleButton.Template></ToggleButton>
<Popup Name=""PART_Popup"" Placement=""Bottom"" AllowsTransparency=""True"" IsOpen=""{TemplateBinding IsDropDownOpen}"" PopupAnimation=""Fade""><Border MinWidth=""{Binding ActualWidth,RelativeSource={RelativeSource TemplatedParent}}"" Background=""#26272C"" CornerRadius=""9"" Padding=""4""><ScrollViewer MaxHeight=""170""><ItemsPresenter/></ScrollViewer></Border></Popup>
</Grid></ControlTemplate>");
 var item=new Style(typeof(ComboBoxItem));item.Setters.Add(new Setter(Control.ForegroundProperty,Brushes.White));
 var hover=new Trigger{Property=ComboBoxItem.IsHighlightedProperty,Value=true};hover.Setters.Add(new Setter(Control.ForegroundProperty,Brushes.Black));item.Triggers.Add(hover);
 combo.ItemContainerStyle=item;return combo;
 }
 void CategoryFields(Panel parent,Job job,string group){
 category=Entry();sub=Entry();
 foreach(string c in Values(null))category.Items.Add(c);
 var grid=new Grid();parent.Children.Add(grid);
 for(int i=0;i<2;i++){
 grid.ColumnDefinitions.Add(new ColumnDefinition());
 var column=new StackPanel{Margin=i==0?new Thickness(0,0,4,0):new Thickness(3,0,0,0)};
 Grid.SetColumn(column,i);grid.Children.Add(column);
 Field(column,i==0?"Tarefa":"Subtarefa",i==0?category:sub);
 }
 string previous=null;
 Action refresh=delegate{
 string key=category.Text.Trim();if(Same(previous,key))return;previous=key;
 sub.SelectedIndex=-1;sub.Text="";sub.Items.Clear();sub.IsEnabled=key!="";
 if(sub.IsEnabled)foreach(string c in Values(key))sub.Items.Add(c);
 };
 var watch=System.ComponentModel.DependencyPropertyDescriptor.FromProperty(ComboBox.TextProperty,typeof(ComboBox));
 EventHandler changed=delegate{refresh();};watch.AddValueChanged(category,changed);
 var current=category;
 Action detach=delegate{watch.RemoveValueChanged(current,changed);};
 releaseCategory=detach;
 category.Text=job==null?group??selectedCat??"":job.category??"";refresh();
 sub.Text=job==null?(Same(category.Text,selectedCat)?selectedSub??"":""):job.subcategory??"";
 var tip=Label("Escolha na lista ou digite para criar.",12,muted);tip.Margin=new Thickness(1,5,0,0);parent.Children.Add(tip);
 }
 Action releaseCategory;
 void Filter(string c,string child){
 selectedCat=c;selectedSub=child;Compact();Render();EnterList();board.ScrollToTop();
 }
 Button PickFilter(bool child){
 string active=child?selectedSub:selectedCat;
 string any=child?"Todas as subtarefas":"Todas as tarefas";
 string none=child?"Sem subtarefa":"Sem tarefa";
 var popup=AnimatedMenu();
 var btn=Btn("",delegate{popup.IsOpen=true;},false,9);
 popup.PlacementTarget=btn;popup.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;
 btn.HorizontalContentAlignment=HorizontalAlignment.Stretch;
 var layout=new DockPanel();var arrow=Label("\uE70D",10,muted);arrow.FontFamily=new FontFamily("Segoe MDL2 Assets");DockPanel.SetDock(arrow,Dock.Right);layout.Children.Add(arrow);
 string title=active==null?(child?"Subtarefas":any):active==""?none:active;
 layout.Children.Add(Label(title,12,active==null?muted:green,true));btn.Content=layout;btn.ToolTip=title;
 btn.Background=active==null?panelInk:surfaceInk;
 var opts=Values(child?selectedCat:null);opts.Insert(0,"");opts.Insert(0,null);
 foreach(string opt in opts){
 var option=new MenuItem{Header=Label(opt==null?any:opt==""?none:opt,13,Brushes.Black),IsChecked=opt==active};
 option.Click+=delegate{Filter(child?selectedCat:opt,child?opt:null);};popup.Items.Add(option);}
 if(!child){popup.Items.Add(new Separator());var create=new MenuItem{Header="＋ Nova tarefa"};create.Click+=delegate{Quick();};popup.Items.Add(create);}return btn;
 }
 void UpdateFilters(){
 categoryBar.Children.Clear();
 categoryBar.Visibility=Visibility.Visible;
 filters.Foreground=purple;
 if(selectedCat!=null)categoryBar.Children.Add(Icon("\uE711","Ver todas as tarefas",delegate{Filter(null,null);}));
 var pair=new Grid();categoryBar.Children.Add(pair);pair.ColumnDefinitions.Add(new ColumnDefinition());pair.Children.Add(PickFilter(false));
 if(!String.IsNullOrEmpty(selectedCat)){pair.ColumnDefinitions.Add(new ColumnDefinition());var b=PickFilter(true);Grid.SetColumn(b,1);pair.Children.Add(b);}
 ResizeBoard();
 }
 void ResizeBoard(){if(showNotes&&notes.IsKeyboardFocusWithin)notes.BringIntoView();}
 void Mode(bool form){board.ScrollToTop();
 topActions.Visibility=tabLine.Visibility=form?Visibility.Collapsed:Visibility.Visible;
 body.Visibility=form?Visibility.Collapsed:Visibility.Visible;
 add.Visibility=form?Visibility.Collapsed:Visibility.Visible;
 status.Foreground=Ink("#FF829B");status.Text="";
 }
 Border backdrop;
 string[] fills={"#3F424E","#FFB547","#A68AF9","#38CE9C"};
 string[] inks={"#F3F4FA","#352207","#22143E","#092F25"};
 string[] states={"A fazer","Em curso","Revisão","Concluída"};
 TextBox categoryName=new TextBox(),search=new TextBox();

 StackPanel tabs=new StackPanel{Orientation=Orientation.Horizontal};
 Grid progress=new Grid{Height=6,Margin=new Thickness(0,4,0,12)};
 ScrollViewer board=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
 Job editing;
 string renaming;
 int tab;
  double dpi=1;
 const double DefaultWidth=388,DefaultHeight=446;
 const double MinWidth=316,MinHeight=268;
 Border surface;
 ScaleTransform zoomPanel=new ScaleTransform();
 bool resizing;
 StackPanel topActions=new StackPanel{Orientation=Orientation.Horizontal};
 Grid tabLine=new Grid{Margin=new Thickness(0,4,0,0)};
 Border topbar=new Border{Background=Ink("#F2151518"),BorderBrush=Ink("#23FFFFFF"),BorderThickness=new Thickness(0,0,0,1),CornerRadius=new CornerRadius(23,23,0,0),Padding=new Thickness(13,9,13,0)};
 void BuildTop(FrameworkElement heading,Button find,Button more){
 var column=new StackPanel();topbar.Child=column;
 var header=new DockPanel();column.Children.Add(header);
 DockPanel.SetDock(topActions,Dock.Right);header.Children.Add(topActions);
 var notesButton=Icon("\uE70B","Notas",delegate{
 showNotes=!showNotes;FoldMotion(notesArea,!showNotes,null);
 if(showNotes){notes.Focus();notes.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(delegate{if(showNotes)notes.BringIntoView();}));}
 });
 foreach(var b in new[]{find,notesButton,more,add})topActions.Children.Add(b);
 add.Margin=new Thickness(10,0,1,0);
 header.Children.Add(heading);
 tabs.HorizontalAlignment=HorizontalAlignment.Left;selector.RenderTransform=slide;tabLine.Children.Add(selector);tabLine.Children.Add(tabs);
 string[] labels={"Todas","Pendentes","Concluídas"};
 for(int i=0;i<3;i++){
 int k=i;
 var b=Btn(labels[i],delegate{if(tab==k){board.ScrollToTop();return;}tab=k;Render();EnterList();board.ScrollToTop();},false,7);
 b.Margin=new Thickness(0);b.Width=84;b.Height=34;b.FontSize=12.5;b.Padding=new Thickness(2,2,2,5);b.Background=Brushes.Transparent;
 tabs.Children.Add(b);
 }
 filters.HorizontalAlignment=HorizontalAlignment.Right;filters.VerticalAlignment=VerticalAlignment.Center;
 filters.Foreground=purple;filters.FontSize=12;filters.Background=Brushes.Transparent;
 tabLine.Children.Add(filters);column.Children.Add(tabLine);
 }
 void FitPanel(){
 double w=width/dpi,h=height/dpi;
 double z=Math.Min(1,w/408.0);
 zoomPanel.ScaleX=zoomPanel.ScaleY=z;
 surface.Width=w/z;surface.Height=h/z;
 d.panelW=w;d.panelH=h;
 cropX=int.MinValue;Crop();
 }
 void InitialSize(){
 var area=Target().WorkingArea;foreach(var mon in Screen.AllScreens)if(mon.DeviceName==d.screen)area=mon.WorkingArea;
 width=Math.Min(area.Width-8,(int)Math.Round(Math.Max(MinWidth,d.panelW>0?d.panelW:DefaultWidth)*dpi));
 height=Math.Min(area.Height-8,(int)Math.Round(Math.Max(MinHeight,d.panelH>0?d.panelH:DefaultHeight)*dpi));
 }
 void SizePanel(int w,int h){
 var bounds=Screen.FromPoint(new System.Drawing.Point(x+12,y+12)).WorkingArea;
 w=Math.Max((int)(MinWidth*dpi),Math.Min(w,bounds.Right-x));
 h=Math.Max((int)(MinHeight*dpi),Math.Min(h,bounds.Bottom-y));
 if(width==w&&height==h)return;
 if(source!=null&&!SetWindowPos(source.Handle,IntPtr.Zero,0,0,w,h,0x16))return;
 width=w;height=h;FitPanel();PositionShadow();
 }
 Grid Frame(Border card){
 var box=new Grid();box.Children.Add(card);
 var grip=new Border{Width=27,Height=25,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,Background=Brushes.Transparent,Margin=new Thickness(0,0,4,4),Cursor=System.Windows.Input.Cursors.SizeNWSE,ToolTip="Arraste para redimensionar · clique duas vezes para restaurar"};
 var mark=new System.Windows.Shapes.Path{Data=Geometry.Parse("M 2,13 L 13,2 M 8,13 L 13,8"),Stroke=muted,StrokeThickness=1.6,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,Opacity=.65};
 grip.Child=mark;box.Children.Add(grip);
 grip.MouseEnter+=delegate{mark.Stroke=purple;mark.BeginAnimation(UIElement.OpacityProperty,Ease(1,140));};grip.MouseLeave+=delegate{mark.Stroke=muted;mark.BeginAnimation(UIElement.OpacityProperty,Ease(.65,180));};
 Pt begin=new Pt();int ow=0,oh=0;
 grip.MouseLeftButtonDown+=(o,e)=>{
 e.Handled=true;
 if(e.ClickCount==2){SizePanel((int)(DefaultWidth*dpi),(int)(DefaultHeight*dpi));Save();return;}
 GetCursorPos(out begin);ow=width;oh=height;resizing=grip.CaptureMouse();
 };
 grip.MouseMove+=delegate{Pt now;if(grip.IsMouseCaptured&&GetCursorPos(out now))SizePanel(ow+now.X-begin.X,oh+now.Y-begin.Y);};
 grip.MouseLeftButtonUp+=delegate{if(grip.IsMouseCaptured)grip.ReleaseMouseCapture();};
 grip.LostMouseCapture+=delegate{resizing=false;Save();};
 return box;
 }
 void SlimScroll(ScrollViewer viewer){
 var style=new Style(typeof(System.Windows.Controls.Primitives.ScrollBar));
 style.Setters.Add(new Setter(FrameworkElement.WidthProperty,9.0));style.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(0,0,0,10)));
 style.Setters.Add(new Setter(Control.TemplateProperty,System.Windows.Markup.XamlReader.Parse(@"
 <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>
 <Grid Background='Transparent'><Track x:Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical'>
 <Track.Thumb><Thumb Cursor='Hand'><Thumb.Template><ControlTemplate TargetType='Thumb'><Grid Background='Transparent'><Border x:Name='bar' Width='3' Background='#95C5DAD8' CornerRadius='3'/></Grid>
 <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bar' Property='Background' Value='#70F8D6'/><Setter TargetName='bar' Property='Width' Value='5'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
 </Track></Grid></ControlTemplate>")));
 viewer.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=style;
 viewer.HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled;
 viewer.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
 var fade=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(780)};
 System.Windows.Controls.Primitives.ScrollBar rail=null;
 Action reveal=delegate{
 if(rail==null){viewer.ApplyTemplate();rail=viewer.Template.FindName("PART_VerticalScrollBar",viewer) as System.Windows.Controls.Primitives.ScrollBar;}
 if(rail==null)return;
 rail.BeginAnimation(UIElement.OpacityProperty,Ease(1,90));fade.Stop();fade.Start();
 };
 fade.Tick+=delegate{if(rail!=null&&(rail.IsMouseOver||rail.IsMouseCaptureWithin))return;fade.Stop();if(rail!=null)rail.BeginAnimation(UIElement.OpacityProperty,Ease(0,250));};
 viewer.ScrollChanged+=(o,e)=>{if(e.OriginalSource==viewer)reveal();};
 viewer.MouseEnter+=delegate{reveal();};
 viewer.PreviewMouseMove+=(o,e)=>{if(e.GetPosition(viewer).X>viewer.ActualWidth-18&&!fade.IsEnabled)reveal();};
 }
 bool busy;
 TextBlock Label(string t,double size,Brush ink,bool bold=false){
 return new TextBlock{Text=t,FontSize=size,Foreground=ink,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};}
 Border Tile(UIElement el,Brush bg,double radius,double pad){
 return new Border{Child=el,Background=bg,CornerRadius=new CornerRadius(radius),Padding=new Thickness(pad)};}
 bool Done(Job j){return j.daily?j.done==day:!String.IsNullOrEmpty(j.done);}
 int Stage(Job j){return Done(j)?3:Math.Max(0,Math.Min(j.stage,2));}
 void CloseEditor(){
 if(releaseCategory!=null){releaseCategory();releaseCategory=null;}
 foreach(FrameworkElement el in new FrameworkElement[]{name,price,daily,categoryName}){var parent=el.Parent as Panel;if(parent!=null)parent.Children.Remove(el);else if(el.Parent is Border)((Border)el.Parent).Child=null;}
 editor.Visibility=Visibility.Collapsed;editor.Children.Clear();editing=null;renaming=null;
 name.Clear();price.Clear();categoryName.Clear();daily.IsChecked=false;Mode(false);ResizeBoard();Rise(body);
 }
 ComboBox groupField;
 TextBox inlineName;
 Border inlineBox;
 StackPanel quickArea=new StackPanel();
 string GroupOf(string task){
 var pair=d.grouping.Find(g=>Same(g.task,task));return pair==null?"":pair.group;
 }
 // A lane is a group caption, task card, section header or individual checklist row.
 class Lane {
 public string task,part,caption; public Job item;
 public Lane(string t,string p=null,Job j=null){task=t;part=p;item=j;}
 public bool Card{get{return task!=null&&part==null;}}
 }
 static readonly DependencyProperty LaneProperty=DependencyProperty.RegisterAttached("Lane",typeof(Lane),typeof(Dia));
 static Lane LaneOf(DependencyObject node){return (Lane)node.GetValue(LaneProperty);}
 static int Rank(List<string> order,string name){
 int i=order.FindIndex(x=>Same(x,name));return i<0?int.MaxValue:i;
 }
 void MoveLane(Lane from,Lane to,bool after){
 if(from==null||to==null||from==to)return;
 if(from.Card){
 if(from.task==""||Same(from.task,to.task))return;
 string dest=to.task==null?to.caption:GroupOf(to.task);
 var order=Values(null);order.RemoveAll(t=>Same(t,from.task));
 int pos=to.task==null?order.FindIndex(t=>Same(GroupOf(t),dest)):order.FindIndex(t=>Same(t,to.task));
 if(pos<0)pos=order.Count;else if(after&&to.task!=null)pos++;
 order.Insert(pos,from.task);d.categories=order;d.customOrder=true;AssignGroup(from.task,dest);
 return;
 }
 if(to.task==null)return;
 string target=to.task,part=to.part??"";
 if(from.item!=null){
 var j=from.item;if(j==to.item||!d.jobs.Remove(j))return;
 j.category=target;j.subcategory=part;
 int ix=to.item==null?-1:d.jobs.IndexOf(to.item);
 if(ix<0)d.jobs.Add(j);else d.jobs.Insert(ix+(after?1:0),j);
 Remember(target,part,false);
 }else{
 if(from.part==""||Same(from.task,target)&&Same(from.part,part))return;
 if(!Same(from.task,target)&&(d.jobs.Exists(j=>Same(j.category,target)&&Same(j.subcategory,from.part))||DefaultRate(target,from.part)!=null)){
 status.Text="Já existe uma subtarefa com esse nome no destino.";status.BringIntoView();return;
 }
 var order=SectionOrder(target);
 order.RemoveAll(k=>Same(k,from.part));
 int ix=order.FindIndex(k=>Same(k,part));
 if(ix<0||to.Card)ix=order.Count;else if(after)ix++;
 order.Insert(ix,from.part);
 if(!Same(from.task,target)){
 d.folds.RemoveAll(f=>Same(f.project,target)&&Same(f.section,from.part));
 SectionOrder(from.task).RemoveAll(k=>Same(k,from.part));
 foreach(var job in d.jobs)if(Same(job.category,from.task)&&Same(job.subcategory,from.part))job.category=target;
 foreach(var rate in d.rates)if(Same(rate.project,from.task)&&Same(rate.section,from.part))rate.project=target;
 foreach(var f in d.folds)if(Same(f.project,from.task)&&Same(f.section,from.part))f.project=target;
 }
 }
 d.completedTasks.RemoveAll(t=>Same(t,target));Remember(target,null,false);Compact();
 }
 List<string> SectionOrder(string task){
 var saved=d.sectionOrders.Find(x=>Same(x.task,task));
 if(saved==null){saved=new SectionOrderData{task=task};d.sectionOrders.Add(saved);
 if(d.jobs.Exists(j=>Same(j.category,task)&&String.IsNullOrEmpty(j.subcategory)))saved.names.Add("");
 }
 var names=Values(task);var seen=new HashSet<string>(saved.names,StringComparer.OrdinalIgnoreCase);
 foreach(var n in names)if(seen.Add(n))saved.names.Add(n);
 return saved.names;
 }
 readonly Canvas dragLayer=new Canvas{IsHitTestVisible=false,ClipToBounds=true};
 readonly DispatcherTimer panDrag=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(16)};
 Border ghost,guide,ungroup;
 FrameworkElement lifted,aim;
 Lane moving,destination;bool below;
 Point pointer;
 void DragHandle(Button handle,FrameworkElement block,Lane lane,string title){
 block.SetValue(LaneProperty,lane);
 if(lane.item==null&&(lane.Card?lane.task=="":lane.part==""))return;
 Point start=new Point();
 handle.PreviewMouseLeftButtonDown+=(o,e)=>start=e.GetPosition(board);
 handle.PreviewMouseMove+=(o,e)=>{
 if(!handle.IsMouseCaptured||e.LeftButton!=System.Windows.Input.MouseButtonState.Pressed||moving!=null||inlineName!=null)return;
 var pt=e.GetPosition(board);
 if(Math.Abs(pt.X-start.X)<6&&Math.Abs(pt.Y-start.Y)<6)return;
 if(!board.CaptureMouse())return;
 e.Handled=true;BeginLift(block,lane,title);AimList(pt);
 };
 }
 void BeginLift(FrameworkElement block,Lane lane,string title){
 moving=lane;lifted=block;block.Opacity=.42;
 ghost=Tile(Label(title,13,green,true),Ink("#FA302C48"),9,8);ghost.MaxWidth=board.ActualWidth*.68;
 guide=new Border{Height=3,Background=purple,CornerRadius=new CornerRadius(2),Visibility=Visibility.Hidden};
 dragLayer.Children.Add(guide);dragLayer.Children.Add(ghost);Rise(ghost);
 if(lane.Card){
 ungroup=Tile(Label("Mover para fora do grupo",12,green,true),Ink("#FF292636"),8,7);
 Canvas.SetRight(ungroup,8);Canvas.SetTop(ungroup,1);dragLayer.Children.Add(ungroup);
 }
 board.Cursor=System.Windows.Input.Cursors.SizeAll;
 }
 void AimList(Point pt){
 pointer=pt;
 Canvas.SetLeft(ghost,Math.Max(0,Math.Min(board.ActualWidth-ghost.ActualWidth-8,pt.X+12)));
 Canvas.SetTop(ghost,pt.Y>board.ActualHeight-52?pt.Y-42:pt.Y+13);
 bool inside=pt.X>=0&&pt.Y>=0&&pt.X<board.ActualWidth&&pt.Y<board.ActualHeight;
 if(inside&&(pt.Y<26||pt.Y>board.ActualHeight-26))panDrag.Start();else panDrag.Stop();
 FrameworkElement hit=null;Lane lane=null;
 if(inside&&ungroup!=null&&pt.Y<34&&pt.X>board.ActualWidth-ungroup.ActualWidth-10){
 hit=ungroup;lane=new Lane(null){caption=""};panDrag.Stop();
 }else if(inside){
 var result=VisualTreeHelper.HitTest(board,pt);var node=result==null?null:result.VisualHit;
 while(node is Visual&&node!=board){
 var candidate=LaneOf(node);
 if(candidate!=null&&candidate.Card&&!moving.Card){
 // Small gaps between rows still belong to the nearest row.
 for(int offset=-4;offset<=4;offset+=8){
 var near=VisualTreeHelper.HitTest(board,new Point(pt.X,pt.Y+offset));
 var ancestor=near==null?null:near.VisualHit;
 while(ancestor is Visual&&ancestor!=board){
 var n=LaneOf(ancestor);
 if(n!=null){
 if(n.item!=null&&moving.item!=null&&Same(n.task,candidate.task)){hit=ancestor as FrameworkElement;lane=n;}
 break;
 }
 ancestor=VisualTreeHelper.GetParent(ancestor);
 }
 if(hit!=null)break;
 }
 if(hit!=null)break;
 }
 if(candidate!=null&&(moving.Card?(candidate.Card||candidate.task==null):(candidate.task!=null&&(moving.item!=null||candidate.item==null)))){
 hit=node as FrameworkElement;lane=candidate;break;}
 node=VisualTreeHelper.GetParent(node);
 }
 }
 if(hit==lifted||hit==null){guide.Visibility=Visibility.Hidden;destination=null;aim=null;return;}
 var pos=hit.TranslatePoint(new Point(),board);
 bool after=lane.task==null||(!moving.Card&&lane.Card)||pt.Y>pos.Y+hit.ActualHeight*.5;
 if(aim!=hit||after!=below){
 var pulse=Ease(1,140);pulse.From=.35;guide.BeginAnimation(UIElement.OpacityProperty,pulse);
 }
 aim=hit;destination=lane;below=after;
 guide.Visibility=Visibility.Visible;guide.Width=hit.ActualWidth;
 Canvas.SetLeft(guide,pos.X);Canvas.SetTop(guide,Math.Max(0,Math.Min(board.ActualHeight-3,pos.Y+(after?hit.ActualHeight:0)-1)));
 }
 void FinishLift(bool commit){
 if(moving==null)return;
 var from=moving;var to=destination;moving=destination=null;aim=null;
 lifted.Opacity=1;lifted=null;dragLayer.Children.Clear();ghost=guide=ungroup=null;
 board.Cursor=null;panDrag.Stop();if(board.IsMouseCaptured)board.ReleaseMouseCapture();
 if(!commit||to==null)return;
 animateCards=from.Card;var old=Positions();MoveLane(from,to,below);Save();Render();board.UpdateLayout();
 if(!SystemParameters.ClientAreaAnimation)return;
 foreach(var pair in Positions()){
 FrameworkElement prior;if(!old.TryGetValue(pair.Key,out prior))continue;
 var el=pair.Value;double dy=(double)prior.GetValue(PreviousYProperty)-(double)el.GetValue(PreviousYProperty);
 if(Math.Abs(dy)<1)continue;
 var shift=new TranslateTransform();el.RenderTransform=shift;
 var slideIn=Settle(0,260);slideIn.From=Math.Max(-96,Math.Min(96,dy));slideIn.FillBehavior=FillBehavior.Stop;
 shift.BeginAnimation(TranslateTransform.YProperty,slideIn);
 }
 }
 static readonly DependencyProperty PreviousYProperty=DependencyProperty.RegisterAttached("PreviousY",typeof(double),typeof(Dia));
 Dictionary<object,FrameworkElement> Positions(){
 var map=new Dictionary<object,FrameworkElement>();
 foreach(FrameworkElement tile in list.Children){
 var lane=LaneOf(tile);if(lane==null||!lane.Card)continue;
 if(animateCards){Track(map,tile,lane.task);continue;}
 var contents=(StackPanel)((StackPanel)((Border)tile).Child).Children[1];
 if(contents.Visibility!=Visibility.Visible)continue;
 foreach(FrameworkElement child in contents.Children){
 var part=LaneOf(child);
 if(part!=null)Track(map,child,SectionKey(part.task,part.part));
 var rows=child as StackPanel;if(rows==null||rows.Visibility!=Visibility.Visible)continue;
 foreach(FrameworkElement row in rows.Children){var item=LaneOf(row);if(item!=null)Track(map,row,item.item);}
 }
 }
 return map;
 }
 bool animateCards;
 void Track(Dictionary<object,FrameworkElement> map,FrameworkElement element,object key){
 double y=element.TranslatePoint(new Point(),board).Y;
 if(y>board.ActualHeight||y+element.ActualHeight<0)return;
 element.SetValue(PreviousYProperty,y);map[key]=element;
 }
 void WireList(){
 panDrag.Tick+=delegate{if(moving!=null){board.ScrollToVerticalOffset(board.VerticalOffset+(pointer.Y<26?-9:9));AimList(pointer);}};
 board.PreviewMouseMove+=(o,e)=>{if(moving!=null){e.Handled=true;AimList(e.GetPosition(board));}};
 board.PreviewMouseLeftButtonUp+=(o,e)=>{if(moving!=null){e.Handled=true;AimList(e.GetPosition(board));FinishLift(true);}};
 board.LostMouseCapture+=delegate{if(!board.IsMouseCaptured)FinishLift(false);};
 board.PreviewKeyDown+=(o,e)=>{if(moving!=null&&e.Key==System.Windows.Input.Key.Escape){e.Handled=true;FinishLift(false);}};
 }
 void AssignGroup(string task,string value){
 d.grouping.RemoveAll(g=>Same(g.task,task));
 if(value!="")d.grouping.Add(new TaskGroup{task=task,group=value});
 }
 bool ConfirmDelete(string group){
 string msg=(group==""?"Excluir todos os itens de «Sem tarefa»":"Excluir a tarefa «"+group+"» e todos os itens vinculados")+" ("+d.jobs.FindAll(j=>Same(j.category??"",group)).Count+")? Essa ação não pode ser desfeita.";
 return MessageBox.Show(msg,"Meu Dia",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
 }
 void DeleteTask(string key){
 d.sectionOrders.RemoveAll(v=>Same(v.task,key));d.jobs.RemoveAll(j=>Same(j.category??"",key));
 d.categories.RemoveAll(c=>Same(c,key));d.rates.RemoveAll(r=>Same(r.project,key));
 d.folds.RemoveAll(f=>Same(f.project,key));AssignGroup(key,"");
 d.completedTasks.RemoveAll(t=>Same(t,key));selectedCat=selectedSub=null;
 }
 void CancelInline(){
 if(inlineBox!=null&&inlineBox.Parent is Panel)((Panel)inlineBox.Parent).Children.Remove(inlineBox);
 inlineName=null;inlineBox=null;submitInline=null;
 }
 Action submitInline;
 void Quick(string task=null,string part="",Panel target=null,bool withGroup=false){
 if(inlineName!=null){inlineName.Focus();inlineName.BringIntoView();return;}
 CancelInline();
 var panel=new StackPanel();
 var input=inlineName=new TextBox{MaxLength=task==null?60:180};
 var groupInput=new TextBox{MaxLength=60};
 foreach(var t in new[]{input,groupInput}){t.Foreground=green;t.Background=Brushes.Transparent;t.CaretBrush=purple;t.Padding=new Thickness(6);t.BorderThickness=new Thickness(0);}
 if(withGroup)Field(panel,"Grupo",groupInput);
 var row=new DockPanel();panel.Children.Add(row);
 var error=Label("",12,Ink("#FF849B"));panel.Children.Add(error);
 submitInline=delegate{
 string value=input.Text.Trim(),label=groupInput.Text.Trim();
 if(value==""){input.Focus();return;}
 if(withGroup&&label==""){groupInput.Focus();return;}
 string key=task??value;
 if(task==null){
 if(Same(value,"Sem tarefa")||Values(null).Exists(t=>Same(t,value))){error.Visibility=Visibility.Visible;error.Text="Escolha outro nome para a tarefa.";return;}
 d.categories.Add(value);AssignGroup(value,label);
 }else{
 var rate=DefaultRate(task,part);
 d.jobs.Add(new Job{title=value,category=task,subcategory=part,price=rate==null?0:rate.amount});
 d.completedTasks.RemoveAll(t=>Same(t,task));Remember(task,part,false);
 }
 Remember(key,null,false);CancelInline();selectedCat=selectedSub=null;tab=0;
 search.Clear();Save();Render();
 foreach(FrameworkElement el in list.Children)if(Same(el.Tag as string,key)){el.BringIntoView();break;}
 };
 foreach(var b in new[]{Icon("\uE711","Cancelar",CancelInline),Icon("\uE73E","Salvar",submitInline)}){DockPanel.SetDock(b,Dock.Right);row.Children.Add(b);}
 var lineInput=new StackPanel();row.Children.Add(lineInput);
 Field(lineInput,task==null?"Nome da tarefa":part==""?"Nome da subtarefa":"Nome do item",input);
 error.Visibility=Visibility.Collapsed;
 panel.PreviewKeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Escape){CancelInline();e.Handled=true;}else if(e.Key==System.Windows.Input.Key.Enter){submitInline();e.Handled=true;}};
 inlineBox=Tile(panel,Ink("#EE202129"),10,8);(target??quickArea).Children.Insert(target==null?0:1,inlineBox);
 Rise(inlineBox);var focus=withGroup?groupInput:input;focus.Focus();focus.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(delegate{if(focus.IsVisible){focus.Focus();focus.BringIntoView();}}));
 }
 void OpenEditor(Job job,string group,bool editingCategory,string part=null){
 if(inlineName!=null){inlineName.Focus();inlineName.BringIntoView();return;}
 if(editor.Visibility==Visibility.Visible){status.Text="Salve ou cancele a edição primeiro.";return;}
 Mode(true);editing=job;renaming=editingCategory?group:null;
 editor.Visibility=Visibility.Visible;
 var form=new StackPanel();Rise(form);editor.Children.Add(Tile(form,Ink("#AC14161D"),16,16));
 string heading=editingCategory?(group==null?"Nova tarefa":"Editar tarefa"):(job==null?"Nova tarefa":"Editar item");
 Row(form,Label(heading,19,green,true),Icon("\uE711","Fechar sem salvar",CloseEditor));
 if(editingCategory){
 groupField=Entry();foreach(var binding in d.grouping)if(!groupField.Items.Contains(binding.group))groupField.Items.Add(binding.group);
 groupField.Text=GroupOf(group);Field(form,"Grupo (opcional)",groupField);
 categoryName.Text=group??"";Field(form,"Nome da tarefa",categoryName);
 }else{
 name.Text=job==null?"":job.title;price.Text=job==null||job.price==0?"":job.price.ToString("0.00",CurrencyCulture());
 daily.IsChecked=job!=null&&job.daily;
 CategoryFields(form,job,group);if(part!=null)sub.Text=part;
 Field(form,"Nome do item",name);
 var pair=new StackPanel();daily.Margin=new Thickness(16,19,14,0);Row(form,pair,daily);
 Field(pair,"Preço da tarefa ("+codes[CurrencyIndex()]+")",price);PriceControls(form);
 }
 var save=Btn(job!=null||renaming!=null?"Salvar alterações":editingCategory?"Criar tarefa":"Criar tarefa",delegate{Commit(editingCategory);},true);save.Background=Spectrum();save.Foreground=Ink("#071410");save.Padding=new Thickness(16,9,16,9);
 var bottom=new DockPanel{Margin=new Thickness(0,18,0,0)};form.Children.Add(bottom);
 foreach(Button b in new[]{save,Btn("Cancelar",CloseEditor)}){DockPanel.SetDock(b,Dock.Right);bottom.Children.Add(b);}
 if(job!=null||renaming!=null){
 var del=Btn("Excluir",delegate{busy=true;try{
 if(editingCategory){if(!ConfirmDelete(group))return;DeleteTask(group);}
 else{
 if(MessageBox.Show("Excluir “"+job.title+"”?","Meu Dia",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 d.jobs.Remove(job);
 }
 Compact();CloseEditor();Save();Render();
 }finally{busy=false;}});del.Foreground=Ink("#FF849B");del.HorizontalAlignment=HorizontalAlignment.Left;bottom.Children.Add(del);
 }else bottom.Children.Add(new Border());
 var input=editingCategory?categoryName:name;input.Focus();input.SelectAll();input.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(delegate{if(input.IsVisible){input.Focus();input.BringIntoView();}}));
 }
 void Commit(bool editingCategory){
 if(editingCategory){
 string n=categoryName.Text.Trim();
 if(n==""||String.Equals(n,"Sem tarefa",StringComparison.OrdinalIgnoreCase)){status.Text="Informe o nome da tarefa.";return;}
 foreach(string c in d.categories)if(c!=renaming&&String.Equals(n,c,StringComparison.OrdinalIgnoreCase)){status.Text="Essa tarefa já existe.";return;}
 if(renaming!=null){foreach(var order in d.sectionOrders)if(Same(order.task,renaming))order.task=n;AssignGroup(renaming,"");if(d.completedTasks.Remove(renaming))d.completedTasks.Add(n);}
 AssignGroup(n,groupField.Text.Trim());
 if(renaming==null){d.categories.Add(n);selectedCat=selectedSub=null;}
 else{foreach(var pref in d.folds)if(Same(pref.project,renaming))pref.project=n;foreach(Rate r in d.rates)if(Same(r.project,renaming))r.project=n;d.categories[d.categories.IndexOf(renaming)]=n;foreach(Job j in d.jobs)if(Same(j.category,renaming))j.category=n;selectedCat=selectedSub=null;}
 }else{
 decimal v=0;string s=price.Text.Trim();
 if(name.Text.Trim()==""){status.Text="Digite o nome da tarefa.";name.Focus();name.BringIntoView();return;}
 if(s!=""&&(!decimal.TryParse(s.Replace('.',','),NumberStyles.AllowDecimalPoint,br,out v)||v>999999999||decimal.Round(v,2)!=v)){status.Text="Use um valor como 80,50.";return;}

 string cat=category.Text.Trim(),child=sub.Text.Trim();
 if(cat.Length>60||child.Length>60){status.Text="Use até 60 caracteres por campo.";return;}
 if(cat==""&&child!=""){status.Text="Escolha uma tarefa primeiro.";return;}
 if(Same(cat,"Sem tarefa")||Same(child,"Sem subtarefa")){status.Text="Deixe o campo vazio para remover a classificação.";return;}
 cat=Values(null).Find(x=>Same(x,cat))??cat;
 child=Values(cat).Find(x=>Same(x,child))??child;
 if(shared.IsChecked==true){
 if(child==""||cat==""||s==""){status.Text="Informe a subtarefa e o preço por tarefa.";price.Focus();return;}
 var others=Peers(cat,child);
 int different=others.FindAll(t=>t.price!=v&&t.price!=0).Count;
 if(different>0&&MessageBox.Show("Substituir os preços de "+different+" tarefa(s) em "+cat+" › "+child+" por "+Cash(v)+" cada? Isso inclui tarefas concluídas.","Confirmar preço por tarefa",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 SetRate(cat,child,v);
 }else if(forget.IsChecked==true)d.rates.RemoveAll(r=>Same(r.project,cat)&&Same(r.section,child));
 if(editing==null||!Same(editing.category,cat)||!Same(editing.subcategory,child)){
 Remember(cat,null,false);Remember(cat,child,false);
 }
 hiddenSections.Remove(SectionKey(cat,child));
 var j=editing??new Job();j.category=cat;j.subcategory=child;
 if(!Match(j)){selectedCat=selectedSub=null;}bool ok=Done(j);j.title=name.Text.Trim();j.price=v;j.daily=daily.IsChecked==true;
 d.completedTasks.RemoveAll(t=>Same(t,cat));
 if(cat!=""&&!d.categories.Exists(c=>Same(c,cat)))d.categories.Add(cat);





 if(!ok)j.done="";else if(j.daily)j.done=day;
 if(editing==null)d.jobs.Add(j);
 }
 string reveal=editingCategory?categoryName.Text.Trim():category.Text.Trim();if(editingCategory){
 if(renaming==null)Remember(reveal,null,false);
 Compact();
 }else folded.Remove(reveal);
 CloseEditor();tab=0;search.Clear();Save();Render();foreach(FrameworkElement part in list.Children)if(String.Equals((string)part.Tag,reveal,StringComparison.OrdinalIgnoreCase)){part.BringIntoView();break;}
 }
 Border Item(Job j,Action refreshCounts){
 Border taskRow=null;
 Action changed=delegate{TaskChanged(j,taskRow,refreshCounts);};
 int stage=Stage(j);
 var line=new StackPanel();
 var title=Label(j.title,14,stage==3?muted:green,true);title.ToolTip=j.title;
 if(stage==3)title.TextDecorations=TextDecorations.Strikethrough;
 line.Children.Add(title);



 string detail=(j.daily?"Diária   ":"")+(j.price>0?Cash(j.price):"");
 if(detail!="")line.Children.Add(Label(detail,11,muted));
 var edit=Btn("",delegate{OpenEditor(j,j.category,false);});edit.Content=line;edit.HorizontalContentAlignment=HorizontalAlignment.Stretch;edit.Background=Brushes.Transparent;edit.Padding=new Thickness(3);edit.ToolTip="Editar item ou mover para outra tarefa";
 Button pill=null;
 pill=Btn(states[stage],delegate{
 var choice=AnimatedMenu();choice.PlacementTarget=pill;
 for(int i=0;i<4;i++){
 int k=i;var entry=new MenuItem{Header=states[k],IsChecked=stage==k};
 entry.Click+=delegate{j.stage=k==3?0:k;j.done=k==3?day:"";changed();};
 choice.Items.Add(entry);
 }
 choice.IsOpen=true;
 },false,5);
 pill.Width=79;pill.Height=25;pill.FontSize=12;
 pill.Padding=new Thickness(4,2,4,2);pill.FontWeight=FontWeights.SemiBold;pill.Foreground=Ink(inks[stage]);pill.Background=Ink(fills[stage]);pill.ToolTip="Mudar status";
 var done=Icon(stage==3?"\uE73E":"\uE739",stage==3?"Reabrir":"Concluir",delegate{
 j.done=Done(j)?"":day;changed();});done.Foreground=stage==3?Ink("#61F3C1"):Ink("#8693AA");done.FontSize=16;
 System.Windows.Automation.AutomationProperties.SetName(edit,"Editar "+j.title);
 var row=new DockPanel{Margin=new Thickness(0,3,0,3)};
 foreach(var b in new[]{pill}){DockPanel.SetDock(b,Dock.Right);row.Children.Add(b);}
 row.Children.Add(done);row.Children.Add(edit);
 if(j==changedTask){Pulse(line);PulseStatus(pill);}
 var tint=new SolidColorBrush(Colors.White){Opacity=0};
 taskRow=Tile(row,tint,10,0);DragHandle(edit,taskRow,new Lane(j.category??"",j.subcategory??"",j),j.title);
 taskRow.MouseEnter+=delegate{tint.BeginAnimation(Brush.OpacityProperty,Ease(.068,130));};
 taskRow.MouseLeave+=delegate{tint.BeginAnimation(Brush.OpacityProperty,Ease(0,195));};
 if(j==changedTask&&SystemParameters.ClientAreaAnimation){
 var flash=Ease(0,440);flash.From=.14;flash.FillBehavior=FillBehavior.Stop;
 tint.BeginAnimation(Brush.OpacityProperty,flash);
 if(stage==3)CheckMotion(done);
 }
 return taskRow;
 }
 static readonly SolidColorBrush laser=new SolidColorBrush(),beam=new SolidColorBrush(),edge=new SolidColorBrush(),panelInk=new SolidColorBrush(),surfaceInk=new SolidColorBrush();
 static readonly LinearGradientBrush spectrum=new LinearGradientBrush();
 static LinearGradientBrush Spectrum(){return spectrum;}
 static Color Fade(Color c,byte a){c.A=a;return c;}
 static Color Mix(Color a,Color b,double f){return Color.FromRgb((byte)(a.R+(b.R-a.R)*f),(byte)(a.G+(b.G-a.G)*f),(byte)(a.B+(b.B-a.B)*f));}
 static readonly string[][] presets={
 new[]{"Fósforo","#A6FF42","#0AF3AD"},new[]{"Oceano","#72FFFF","#439BFF"},
 new[]{"Orquídea","#CE9BFF","#FF65C6"},new[]{"Solar","#FFE876","#FF7454"},
 new[]{"Gelo","#F3FFFF","#84C3EA"},new[]{"Aurora","#6EFFD3","#AF8BFF"}};
 readonly System.Windows.Controls.Image projection=new System.Windows.Controls.Image{Width=160,Height=116,Stretch=Stretch.Uniform,IsHitTestVisible=false};
 readonly Border readout=new Border();
 Window themeWindow;
 double drawn=-1;
 void Theme(){
 Color a,b;
 try{a=(Color)ColorConverter.ConvertFromString(d.holoA);b=(Color)ColorConverter.ConvertFromString(d.holoB);}
 catch{a=Colors.GreenYellow;b=Colors.Aquamarine;}
 laser.Color=a;beam.Color=b;edge.Color=Fade(b,84);
 panelInk.Color=Fade(Mix(Color.FromRgb(5,9,14),b,.047),239);
 surfaceInk.Color=Fade(Mix(Color.FromRgb(8,13,17),b,.064),220);
 spectrum.GradientStops.Clear();spectrum.GradientStops.Add(new GradientStop(a,0));spectrum.GradientStops.Add(new GradientStop(b,1));
 double rad=d.holoAngle*Math.PI/180;
 spectrum.StartPoint=new Point(.5-.5*Math.Cos(rad),.5-.5*Math.Sin(rad));spectrum.EndPoint=new Point(1-spectrum.StartPoint.X,1-spectrum.StartPoint.Y);
 topbar.Background=panelInk;topbar.BorderBrush=edge;selector.Background=spectrum;
 if(surface!=null){surface.Background=PanelTint();surface.BorderBrush=edge;}
 if(add!=null&&add.Effect is System.Windows.Media.Effects.DropShadowEffect)((System.Windows.Media.Effects.DropShadowEffect)add.Effect).Color=b;
 if(fill!=null)fill.Effect=Glow(.4);
 var grid=new DrawingGroup();
 using(var c=grid.Open())c.DrawEllipse(new SolidColorBrush(Fade(b,34)),null,new Point(1,1),.72,.72);
 var dots=new DrawingBrush(grid){TileMode=TileMode.Tile,ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,6,6),ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,6,6)};
 readout.Background=dots;drawn=-1;Project(fraction);
 }
 static Geometry Polygon(params Point[] pts){
 var g=new StreamGeometry();using(var c=g.Open()){c.BeginFigure(pts[0],true,true);for(int i=1;i<pts.Length;i++)c.LineTo(pts[i],true,false);}g.Freeze();return g;
 }
 void Project(double amount){
 if(drawn==amount)return;drawn=amount;
 var a=laser.Color;var b=beam.Color;
 var group=new DrawingGroup();
 using(var c=group.Open()){
 c.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,160,116));
 Func<Color,byte,double,Pen> pen=(color,alpha,w)=>new Pen(new SolidColorBrush(Fade(color,alpha)),w);
 var light=new RadialGradientBrush(Fade(a,87),Fade(b,0));
 c.DrawEllipse(light,null,new Point(80,66),78,56);
 Func<double,double,double,Point> p=(x,y,z)=>new Point(80+(x-y)*9.5,76+(x+y)*4.3-z);
 Action<double,double,double,double,double,double,Pen> line=(x,y,z,u,v,h,k)=>c.DrawLine(k,p(x,y,z),p(u,v,h));
 var faint=pen(b,85,.65);var bright=pen(a,214,1);
 for(int i=-4;i<=4;i++){line(i,-4,0,i,4,0,faint);line(-4,i,0,4,i,0,faint);}
 for(int side=-1;side<=1;side+=2){
 for(int j=-1;j<=1;j+=2){
 line(side*3,j*3,0,side*3,j*3,46,faint);
 c.DrawEllipse(Brushes.White,null,p(side*3,j*3,46),1.25,1.25);
 }
 foreach(int z in new[]{0,46}){
 var k=z==0?bright:pen(b,148,.85);
 line(-3,3*side,z,3,3*side,z,k);line(3*side,-3,z,3*side,3,z,k);
 }
 }
 for(int level=0;level<3;level++){
 int n=2-level;
 for(int i=-n;i<=n;i++)for(int j=-n;j<=n;j++){
 double z=level*12,h=z+9;
 var col=Mix(b,a,(level+.5)/3);
 bool on=amount>0&&(level==0||amount>level*.33);
 int alpha=on?114:26;
 var k=pen(col,(byte)(on?200:87),.66);
 var l=p(i-.46,j+.46,h);var m=p(i+.46,j+.46,h);var r=p(i+.46,j-.46,h);
 c.DrawGeometry(new SolidColorBrush(Fade(col,(byte)alpha)),k,Polygon(l,m,p(i+.46,j+.46,z),p(i-.46,j+.46,z)));
 c.DrawGeometry(new SolidColorBrush(Fade(col,(byte)(alpha/3))),k,Polygon(m,r,p(i+.46,j-.46,z),p(i+.46,j+.46,z)));
 c.DrawGeometry(new SolidColorBrush(Fade(Mix(col,Colors.White,.32),(byte)(alpha+36))),k,Polygon(l,m,r,p(i-.46,j-.46,h)));
 }}
 for(int i=-6;i<=6;i++){
 double h=13+amount*17-Math.Abs(i)*2+(i%2)*3;
 c.DrawLine(pen(a,48,5),new Point(80+i*2.4,47),new Point(80+i*2.4,47-h));
 c.DrawLine(pen(a,195,1.1),new Point(80+i*2.4,47),new Point(80+i*2.4,47-h));
 }
 c.DrawEllipse(null,bright,new Point(80,19),18,5);
 c.DrawEllipse(null,faint,new Point(80,19),25,7);
 for(int i=0;i<7;i++)c.DrawLine(pen(b,130,.9),new Point(7,27+i*3),new Point(i%3==0?18:12,27+i*3));
 c.DrawLine(faint,new Point(109,43),new Point(131,25));c.DrawLine(faint,new Point(131,25),new Point(152,25));
 c.DrawEllipse(new SolidColorBrush(a),null,new Point(152,25),2,2);
 }
 group.Freeze();projection.Source=new DrawingImage(group);
 var move=new TranslateTransform();projection.RenderTransform=move;var rise=Settle(0,620);rise.From=8;move.BeginAnimation(TranslateTransform.YProperty,rise);
 var fade=Ease(1,480);fade.From=.25;projection.BeginAnimation(UIElement.OpacityProperty,fade);
 }
 void ShowThemes(){
 if(themeWindow!=null){themeWindow.Activate();return;}
 var win=themeWindow=new Window{Title="Meu Dia · Holograma",Width=394,SizeToContent=SizeToContent.Height,Background=panelInk,WindowStartupLocation=WindowStartupLocation.CenterScreen,WindowStyle=WindowStyle.None,AllowsTransparency=true,ResizeMode=ResizeMode.NoResize,Topmost=true};
 var stack=new StackPanel{Margin=new Thickness(20)};
 win.Content=new Border{BorderBrush=edge,BorderThickness=new Thickness(1),Child=stack};
 var title=Label("Holograma",20,green,true);title.MouseLeftButtonDown+=delegate{win.DragMove();};
 Row(stack,title,Icon("\uE711","Cancelar",delegate{win.Close();}));
 string oldA=d.holoA,oldB=d.holoB;double oldAngle=d.holoAngle;bool keep=false;
 var strip=new Border{Background=spectrum,Height=6,CornerRadius=new CornerRadius(3),Margin=new Thickness(0,14,0,15)};stack.Children.Add(strip);
 var choices=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};stack.Children.Add(choices);
 var angle=new Slider{Foreground=beam,Minimum=0,Maximum=360,Value=d.holoAngle,Template=sliderSkin,Margin=new Thickness(0,5,0,10)};
 var inputs=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};stack.Children.Add(inputs);
 var first=new TextBox{Text=oldA};var second=new TextBox{Text=oldB};
 var error=Label("",12,Ink("#FF967D"));
 Action preview=delegate{
 var hex=new System.Text.RegularExpressions.Regex("^#?[0-9a-fA-F]{6}$");
 if(!hex.IsMatch(first.Text)||!hex.IsMatch(second.Text)){error.Text="Use seis dígitos, como #A6FF42.";return;}
 error.Text="";d.holoA="#"+first.Text.TrimStart('#');d.holoB="#"+second.Text.TrimStart('#');d.holoAngle=angle.Value;Theme();
 };
 foreach(var item in presets){
 var swatch=Btn(item[0],delegate{first.Text=item[1];second.Text=item[2];preview();},false,7);
 swatch.Margin=new Thickness(3);swatch.Height=40;swatch.Foreground=Ink("#080D10");swatch.FontWeight=FontWeights.SemiBold;
 swatch.Background=new LinearGradientBrush((Color)ColorConverter.ConvertFromString(item[1]),(Color)ColorConverter.ConvertFromString(item[2]),0);choices.Children.Add(swatch);
 }
 foreach(var t in new[]{first,second}){
 var part=new StackPanel{Margin=new Thickness(3)};inputs.Children.Add(part);
 t.Background=Brushes.Transparent;t.Foreground=green;t.CaretBrush=laser;t.Padding=new Thickness(6);t.BorderThickness=new Thickness(0);t.MaxLength=7;
 var box=new DockPanel();part.Children.Add(box);
 var pick=Btn("",delegate{
 using(var dialog=new System.Windows.Forms.ColorDialog()){
 dialog.FullOpen=true;dialog.Color=System.Drawing.ColorTranslator.FromHtml(t==first?d.holoA:d.holoB);
 if(dialog.ShowDialog()==System.Windows.Forms.DialogResult.OK)t.Text=String.Format("#{0:X2}{1:X2}{2:X2}",dialog.Color.R,dialog.Color.G,dialog.Color.B);
 }
 },false,6);
 pick.ToolTip="Escolher cor";pick.Background=t==first?laser:beam;pick.Width=25;pick.Height=28;pick.Margin=new Thickness(5,0,2,6);pick.VerticalAlignment=VerticalAlignment.Bottom;
 DockPanel.SetDock(pick,Dock.Right);box.Children.Add(pick);var hexPanel=new StackPanel();box.Children.Add(hexPanel);
 Field(hexPanel,t==first?"Cor inicial":"Cor final",t);t.TextChanged+=delegate{preview();};
 }
 var degrees=Label("Ângulo   "+Math.Round(angle.Value)+"°",13,green);degrees.Margin=new Thickness(3,14,0,0);stack.Children.Add(degrees);
 angle.ValueChanged+=delegate{degrees.Text="Ângulo   "+Math.Round(angle.Value)+"°";preview();};stack.Children.Add(angle);stack.Children.Add(error);
 var apply=Btn("Aplicar tema",delegate{preview();if(error.Text!="")return;keep=true;win.Close();},true);apply.Background=spectrum;apply.Foreground=Ink("#06110B");apply.Height=38;stack.Children.Add(apply);
 win.Closed+=delegate{themeWindow=null;if(!keep){d.holoA=oldA;d.holoB=oldB;d.holoAngle=oldAngle;Theme();}Save();};
 win.Show();
 }
 static System.Windows.Media.Effects.DropShadowEffect Glow(double opacity){
 return new System.Windows.Media.Effects.DropShadowEffect{Color=beam.Color,BlurRadius=17,ShadowDepth=0,Opacity=opacity};
 }
 static DoubleAnimation Ease(double to,int ms){
 return new DoubleAnimation(to,TimeSpan.FromMilliseconds(SystemParameters.ClientAreaAnimation?ms:0)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
 }
 static readonly Brush reflection=Reflection();
 static Brush Reflection(){
 var brush=new RadialGradientBrush(Color.FromArgb(49,255,255,255),Colors.Transparent){
 Center=new Point(.5,.86),GradientOrigin=new Point(.5,.86),RadiusX=.65,RadiusY=.93};
 brush.Freeze();return brush;
 }
 static DoubleAnimation Settle(double to,int ms){
 var a=Ease(to,ms);a.EasingFunction=new BackEase{Amplitude=.65,EasingMode=EasingMode.EaseOut};return a;
 }
 static void Motion(AnimatedButton b){
 var scale=new ScaleTransform();b.RenderTransformOrigin=new Point(.5,.5);b.RenderTransform=scale;
 Action update=delegate{
 bool active=b.IsMouseOver||b.IsKeyboardFocused;
 bool pressed=b.IsPressed;
 // Keep the movement of wide rows within a couple of pixels.
 double amount=Math.Min(1,48/Math.Max(1,b.ActualWidth));
 double target=1+amount*(pressed?-.085:active?.038:0);
 var animation=pressed?Ease(target,85):Settle(target,260);
 scale.BeginAnimation(ScaleTransform.ScaleXProperty,animation);
 scale.BeginAnimation(ScaleTransform.ScaleYProperty,animation);
 if(!b.IsLoaded)return;
 var sheen=b.Template.FindName("Sheen",b) as Border;
 if(sheen!=null)sheen.BeginAnimation(UIElement.OpacityProperty,Ease(pressed?1:active?.62:0,pressed?80:185));
 };
 b.MouseEnter+=delegate{update();};b.MouseLeave+=delegate{update();};
 b.IsKeyboardFocusedChanged+=delegate{update();};
 b.PressChanged=update;
 }
 class AnimatedButton:Button{
 public Action PressChanged;
 protected override void OnIsPressedChanged(DependencyPropertyChangedEventArgs e){
 base.OnIsPressedChanged(e);
 if(PressChanged!=null)PressChanged();
 }
 }
 static void CheckMotion(Button button){
 var glyph=button.Content;
 var mark=new System.Windows.Shapes.Path{
 Data=Geometry.Parse("M 1,8 L 6,13 L 16,3"),Stroke=button.Foreground,StrokeThickness=1.8,
 StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
 StrokeDashArray=new DoubleCollection{13,13},Width=18,Height=16
 };
 button.Content=mark;
 var draw=Ease(0,280);draw.From=13;
 draw.Completed+=delegate{button.Content=glyph;};
 mark.BeginAnimation(System.Windows.Shapes.Shape.StrokeDashOffsetProperty,draw);
 }
 static void PulseStatus(Button pill){
 if(!SystemParameters.ClientAreaAnimation)return;
 var light=Glow(.0);light.Color=((SolidColorBrush)pill.Background).Color;pill.Effect=light;
 var fade=Ease(0,480);fade.From=.52;fade.Completed+=delegate{pill.Effect=null;};
 light.BeginAnimation(System.Windows.Media.Effects.DropShadowEffect.OpacityProperty,fade);
 }
 static void Pulse(FrameworkElement element){
 if(!SystemParameters.ClientAreaAnimation)return;
 var scale=new ScaleTransform();element.RenderTransformOrigin=new Point(.5,.5);element.RenderTransform=scale;
 var pop=Settle(1,295);pop.From=.94;pop.FillBehavior=FillBehavior.Stop;
 scale.BeginAnimation(ScaleTransform.ScaleXProperty,pop);scale.BeginAnimation(ScaleTransform.ScaleYProperty,pop);
 }
 Job changedTask;
 void TaskChanged(Job job,Border row=null,Action refreshCounts=null){
 Save();changedTask=job;
 try{
 // Filtered tabs may lose the row or even the whole project.
 var parent=row==null?null:row.Parent as Panel;
 if(tab!=0||parent==null||searchDelay.IsEnabled||day!=DateTime.Today.ToString("yyyyMMdd")){Render();return;}
 int at=parent.Children.IndexOf(row);
 bool focused=row.IsKeyboardFocusWithin;
 var next=Item(job,refreshCounts);
 parent.Children.RemoveAt(at);parent.Children.Insert(at,next);
 refreshCounts();UpdateTotals();
 if(focused)((DockPanel)next.Child).Children[1].Focus();
 }finally{changedTask=null;}
 }
 TextBlock Chevron(bool closed,int size){
 var glyph=Label("\uE70D",size,muted);
 glyph.RenderTransformOrigin=new Point(.5,.5);
 glyph.RenderTransform=new RotateTransform(closed?-90:0);
 return glyph;
 }
 static void Turn(TextBlock glyph,bool closed){
 var turn=(RotateTransform)glyph.RenderTransform;
 turn.BeginAnimation(RotateTransform.AngleProperty,Settle(closed?-90:0,closed?210:270));
 }
 static void FadeIn(FrameworkElement el,int delay){
 var fade=Ease(1,165);fade.From=0;fade.BeginTime=TimeSpan.FromMilliseconds(delay);fade.FillBehavior=FillBehavior.Stop;
 el.Opacity=0;
 fade.Completed+=delegate{el.Opacity=1;};
 el.BeginAnimation(UIElement.OpacityProperty,fade);
 }
 void EnterList(){
 if(!SystemParameters.ClientAreaAnimation)return;
 // Limit the cascade to the first visible cards, even for very large projects.
 for(int i=0;i<Math.Min(5,list.Children.Count);i++){
 var card=(FrameworkElement)list.Children[i];
 var shift=new TranslateTransform();card.RenderTransform=shift;
 var move=Ease(0,210);move.From=7;move.BeginTime=TimeSpan.FromMilliseconds(i*24);
 shift.BeginAnimation(TranslateTransform.YProperty,move);
 FadeIn(card,i*24);
 }
 }
 static void Rise(FrameworkElement el){
 if(!SystemParameters.ClientAreaAnimation)return;
 var shift=new TranslateTransform();el.RenderTransform=shift;
 var y=Ease(0,255);y.From=10;shift.BeginAnimation(TranslateTransform.YProperty,y);
 var a=Ease(1,235);a.From=.15;el.BeginAnimation(UIElement.OpacityProperty,a);
 }
 void Orb(Button b){
 b.Width=b.Height=38;b.Padding=new Thickness(0);b.Background=Spectrum();var halo=Glow(.42);b.Effect=halo;b.ToolTip="Nova tarefa";
 System.Windows.Automation.AutomationProperties.SetName(b,"Nova tarefa");
 var content=new StackPanel{Orientation=Orientation.Horizontal,ClipToBounds=true};
 var symbol=Label("+",23,Ink("#071410"),true);symbol.Width=30;symbol.TextAlignment=TextAlignment.Center;content.Children.Add(symbol);
 var caption=Label("Nova tarefa",13,Ink("#071410"),true);caption.Width=0;caption.Opacity=0;content.Children.Add(caption);
 b.Content=content;
 var turn=new RotateTransform();symbol.RenderTransformOrigin=new Point(.5,.5);symbol.RenderTransform=turn;
 Action<bool> animate=wide=>{
 halo.BeginAnimation(System.Windows.Media.Effects.DropShadowEffect.OpacityProperty,Ease(wide?.82:.42,230));
 halo.BeginAnimation(System.Windows.Media.Effects.DropShadowEffect.BlurRadiusProperty,Ease(wide?25:17,285));
 turn.BeginAnimation(RotateTransform.AngleProperty,Settle(wide?90:0,380));
 b.BeginAnimation(FrameworkElement.WidthProperty,Ease(wide?121:38,310));
 caption.BeginAnimation(FrameworkElement.WidthProperty,Ease(wide?83:0,310));
 caption.BeginAnimation(UIElement.OpacityProperty,Ease(wide?1:0,185));
 };
 Action expand=delegate{animate(b.IsMouseOver||b.IsKeyboardFocusWithin);};
 b.MouseEnter+=delegate{expand();};b.MouseLeave+=delegate{expand();};b.IsKeyboardFocusWithinChanged+=delegate{expand();};
 }
 Border fill;double fraction;
 void DrawProgress(double value){Project(value);
 if(value!=fraction&&fill!=null)Pulse(percent);
 if(fill==null){
 progress.Children.Add(new Border{Background=Ink("#26FFFFFF"),CornerRadius=new CornerRadius(10)});
 fill=new Border{HorizontalAlignment=HorizontalAlignment.Left,Width=0,CornerRadius=new CornerRadius(10),Background=Spectrum(),Effect=Glow(.48)};
 progress.Children.Add(fill);
 progress.SizeChanged+=(sender,args)=>{
 if(args.PreviousSize.Width==0){fill.BeginAnimation(FrameworkElement.WidthProperty,Ease(progress.ActualWidth*fraction,380));return;}
 fill.BeginAnimation(FrameworkElement.WidthProperty,null);fill.Width=progress.ActualWidth*fraction;
 };
 }
 progress.ToolTip=percent.Text+" concluído";
 if(fraction==value)return;
 fraction=value;
 fill.BeginAnimation(FrameworkElement.WidthProperty,Ease(progress.ActualWidth*fraction,380));
 }
 // Animate the body alone so the header remains clickable, including mid-transition.
 bool searchOpen;
 void ToggleSearch(bool open){
 searchOpen=open;
 FoldMotion(searchBox,!open,null);
 if(open){board.ScrollToTop();search.Focus();}else search.Clear();
 }
 static void FoldMotion(FrameworkElement body,bool collapse,Action populate){
 var transition=new object();body.Tag=transition;
 double from=body.Visibility==Visibility.Collapsed?0:double.IsNaN(body.Height)?body.ActualHeight:body.Height;
 double alpha=body.Visibility==Visibility.Collapsed?0:body.Opacity;
 body.BeginAnimation(FrameworkElement.HeightProperty,null);
 body.BeginAnimation(UIElement.OpacityProperty,null);
 body.Height=double.NaN;
 body.Visibility=Visibility.Visible;body.IsHitTestVisible=!collapse;
 var group=body as StackPanel;
 if(!collapse&&populate!=null&&group.Children.Count==0)populate();
 body.ClipToBounds=true;
 Action finish=delegate{
 body.ClipToBounds=false;
 body.Visibility=collapse?Visibility.Collapsed:Visibility.Visible;
 if(collapse&&populate!=null)group.Children.Clear();
 body.Height=double.NaN;
 };
 if(!SystemParameters.ClientAreaAnimation){finish();return;}
 body.Measure(new Size(Math.Max(1,((FrameworkElement)body.Parent).ActualWidth),double.PositiveInfinity));
 double to=collapse?0:Math.Max(0,body.DesiredSize.Height-body.Margin.Top-body.Margin.Bottom);
 if(Math.Abs(to-from)<.5){finish();return;}
 var size=Ease(to,collapse?195:280);size.From=from;
 var fade=Ease(collapse?0:1,collapse?175:235);fade.From=alpha;
 // A previous completion may already be queued when the user reverses direction.
 size.Completed+=delegate{
 if(body.Tag!=transition)return;
 body.BeginAnimation(FrameworkElement.HeightProperty,null);
 body.BeginAnimation(UIElement.OpacityProperty,null);
 finish();
 };
 body.BeginAnimation(UIElement.OpacityProperty,fade);
 body.BeginAnimation(FrameworkElement.HeightProperty,size);
 }
 static Grid ProjectProgress(int done,int total,Brush accent){
 var ring=new Grid{Width=12,Height=12,Margin=new Thickness(0,0,5,0)};
 ring.Children.Add(new System.Windows.Shapes.Ellipse{Stroke=done==total?accent:Ink("#38FFFFFF"),StrokeThickness=1.6});
 if(done>0&&done<total){
 double part=(double)done/total,angle=part*Math.PI*2;
 var arc=new PathFigure{StartPoint=new Point(6,1),IsFilled=false};
 arc.Segments.Add(new ArcSegment(new Point(6+5*Math.Sin(angle),6-5*Math.Cos(angle)),new Size(5,5),0,part>.5,SweepDirection.Clockwise,true));
 ring.Children.Add(new System.Windows.Shapes.Path{Data=new PathGeometry(new[]{arc}),Stroke=accent,StrokeThickness=1.8,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
 }
 return ring;
 }
 readonly TextBlock timeLabel=new TextBlock();
 void RefreshTime(){
 var now=DateTime.Now;
 timeLabel.Text=now.ToString("HH:mm",br);
 if(day!=now.ToString("yyyyMMdd"))Render();
 clock.Interval=TimeSpan.FromMilliseconds(60010-now.Second*1000-now.Millisecond);clock.Start();
 }
 static int Completed(List<Job> jobs,Predicate<Job> done){
 int n=0;foreach(Job j in jobs)if(done(j))n++;return n;
 }
 void UpdateTotals(){
 int visibleCount=0,finished=0;decimal total=0;
 var emptyTasks=new HashSet<string>(d.categories,StringComparer.OrdinalIgnoreCase);
 foreach(Job j in d.jobs)emptyTasks.Remove(j.category??"");
 if(selectedSub==null)foreach(string key in emptyTasks)if(selectedCat==null||Same(selectedCat,key)){visibleCount++;if(d.completedTasks.Contains(key))finished++;}
 foreach(Job j in d.jobs){if(!Match(j))continue;visibleCount++;if(Done(j))finished++;if(j.done==day)total+=j.price;}
 tools.Visibility=Visibility.Visible;backdrop.Visibility=d.jobs.Count==0&&d.categories.Count==0?Visibility.Collapsed:Visibility.Visible; 
 summary.Text=finished+" de "+visibleCount+" concluídas";
 percent.Text=(visibleCount==0?0:Math.Round(100.0*finished/visibleCount))+"%";
 DrawProgress(visibleCount==0?0:(double)finished/visibleCount);


 money.Text=total>0?Cash(total)+" hoje":"";money.ToolTip=money.Text;summary.ToolTip=summary.Text;
 }
 readonly DispatcherTimer searchDelay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(125)};
 void Render(){
 FinishLift(false);
 searchDelay.Stop();
 if(inlineBox!=null&&inlineBox.Parent!=quickArea){((Panel)inlineBox.Parent).Children.Remove(inlineBox);quickArea.Children.Add(inlineBox);}
 var today=DateTime.Today;day=today.ToString("yyyyMMdd");date.Text=today.ToString("ddd, d MMM",br);
 list.Children.Clear();
 UpdateFilters();UpdateTotals();Shift();
 var groups=Values(null);groups.Add("");
 var labels=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 foreach(var g in d.grouping)labels[g.task]=g.group;
 var ranks=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
 for(int k=0;k<groups.Count;k++)ranks[groups[k]]=k;
 if(labels.Count>0)groups.Sort(delegate(string a,string b){
 string ga,gb;labels.TryGetValue(a,out ga);labels.TryGetValue(b,out gb);
 int cmp=StringComparer.CurrentCultureIgnoreCase.Compare(ga,gb);return cmp!=0?cmp:ranks[a].CompareTo(ranks[b]);
 });
 string lastGroup="";
 string q=search.Text.Trim();int index=0;
  var byProject=new Dictionary<string,List<Job>>(StringComparer.OrdinalIgnoreCase);
 var populated=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 foreach(Job task in d.jobs){
 populated.Add(task.category??"");if(!Match(task)||(tab!=0&&(tab==2)!=Done(task)))continue;
 string key=task.category??"";
 if(q!=""&&key.IndexOf(q,StringComparison.OrdinalIgnoreCase)<0&&(task.subcategory??"").IndexOf(q,StringComparison.OrdinalIgnoreCase)<0&&task.title.IndexOf(q,StringComparison.OrdinalIgnoreCase)<0)continue;
 List<Job> bucket;if(!byProject.TryGetValue(key,out bucket))byProject[key]=bucket=new List<Job>();bucket.Add(task);
 }
 foreach(string group in groups){
 Brush color=group==""?muted:(index++%2==0?laser:beam);
 List<Job> jobs;if(!byProject.TryGetValue(group,out jobs))jobs=new List<Job>();
 bool leaf=!populated.Contains(group)&&group!=""&&selectedSub==null;bool checkedTask=leaf&&d.completedTasks.Contains(group);
 if(jobs.Count==0&&((selectedCat!=null&&!Same(selectedCat,group))||group==""||(tab!=0&&(!leaf||(tab==2)!=checkedTask))||group.IndexOf(q,StringComparison.OrdinalIgnoreCase)<0))continue;
 string groupName;if(labels.TryGetValue(group,out groupName)&&!Same(lastGroup,groupName)){
 lastGroup=groupName;var captionGroup=Label(groupName,14,purple,true);captionGroup.Margin=new Thickness(5,6,0,8);captionGroup.SetValue(LaneProperty,new Lane(null){caption=groupName});list.Children.Add(captionGroup);}
 var panel=new StackPanel();var tile=Tile(panel,surfaceInk,7,0);tile.BorderBrush=edge;tile.BorderThickness=new Thickness(1);tile.Padding=new Thickness(6,5,7,5);tile.Margin=new Thickness(0,0,4,10);list.Children.Add(tile);
 string label=group==""?"Sem tarefa":group;
 tile.Tag=group;
 bool closed=q==""&&folded.Contains(group);
 var header=new DockPanel();panel.Children.Add(header);
 var plus=Icon("\uE710","Nova subtarefa para "+label,delegate{Quick(group,"",panel);});plus.Foreground=purple;plus.Background=Brushes.Transparent;
 var rename=Icon("\uE70F","Editar tarefa",delegate{OpenEditor(null,group,true);});rename.FontSize=12;rename.Opacity=0;header.MouseEnter+=delegate{rename.BeginAnimation(UIElement.OpacityProperty,Ease(1,170));};header.MouseLeave+=delegate{if(!rename.IsKeyboardFocusWithin)rename.BeginAnimation(UIElement.OpacityProperty,Ease(0,180));};rename.GotKeyboardFocus+=delegate{rename.BeginAnimation(UIElement.OpacityProperty,Ease(1,120));};
 if(group=="")rename.Visibility=Visibility.Collapsed;
 decimal amount=0;foreach(Job entry in jobs)amount+=entry.price;int completed=Completed(jobs,Done);
 var badge=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(2,0,4,0)};
 if(amount>0){
 var sum=Label(Cash(amount),12,green);sum.MaxWidth=84;sum.Margin=new Thickness(0,0,8,0);sum.ToolTip=sum.Text;badge.Children.Add(sum);
 }
 var count=Label(completed+"/"+jobs.Count,11,completed==jobs.Count&&completed>0?purple:muted,true);
 var meter=new StackPanel{Orientation=Orientation.Horizontal};
 if(jobs.Count>0)meter.Children.Add(ProjectProgress(completed,jobs.Count,color));
 meter.Children.Add(count);
 var counter=Tile(meter,Ink("#12FFFFFF"),10,0);counter.Padding=new Thickness(6,2,7,2);if(leaf){
 var checkTask=Icon(checkedTask?"\uE73E":"\uE739",checkedTask?"Reabrir tarefa":"Concluir tarefa",delegate{
 if(checkedTask)d.completedTasks.Remove(group);else d.completedTasks.Add(group);
 Save();Render();});
 checkTask.Foreground=checkedTask?purple:muted;badge.Children.Add(checkTask);
 }else badge.Children.Add(counter);
 badge.ToolTip=completed+" de "+jobs.Count+" concluídas"+(amount>0?" · "+Cash(amount):"");
 foreach(FrameworkElement el in new FrameworkElement[]{plus,badge,rename}){DockPanel.SetDock(el,Dock.Right);header.Children.Add(el);}
 var contents=new StackPanel();panel.Children.Add(contents);
 Action populate=null;
 var arrow=Chevron(closed,10);
 var main=Btn("",delegate{
 closed=!closed;
 Remember(group,null,closed);Save();
 Turn(arrow,closed);
 FoldMotion(contents,closed,populate);
 });
 main.HorizontalContentAlignment=HorizontalAlignment.Stretch;main.Padding=new Thickness(0);main.Background=Brushes.Transparent;main.ToolTip=label;DragHandle(main,tile,new Lane(group),label);
 {main.ContextMenu=AnimatedMenu();
 var editTask=new MenuItem{Header="Editar tarefa e grupo"};
 editTask.Click+=delegate{OpenEditor(null,group,true);};
 var removeTask=new MenuItem{Header="Excluir tarefa…"};
 removeTask.Click+=delegate{
 if(inlineName!=null){inlineName.Focus();inlineName.BringIntoView();return;}
 busy=true;try{if(ConfirmDelete(group)){DeleteTask(group);Compact();Save();Render();}}finally{busy=false;}
 };
 if(group!="")main.ContextMenu.Items.Add(editTask);
 else{
 removeTask.Header="Excluir todos de Sem tarefa…";
 var trash=Icon("\uE74D","Excluir todos de Sem tarefa",delegate{removeTask.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));});
 trash.Foreground=Ink("#FF97A7");DockPanel.SetDock(trash,Dock.Right);header.Children.Add(trash);
 }
 main.ContextMenu.Items.Add(removeTask);
 }
 var h=new DockPanel();

 arrow.FontFamily=new FontFamily("Segoe MDL2 Assets");arrow.Margin=new Thickness(7,0,5,0);DockPanel.SetDock(arrow,Dock.Left);h.Children.Add(arrow);h.Children.Add(Label(label,15,color,true));main.Content=h;header.Children.Add(main);
 populate=delegate{
 contents.Children.Add(new Border{Height=1,Background=Ink("#20FFFFFF"),Margin=new Thickness(0,4,0,2)});
 var sections=new List<string>();
  var bySection=new Dictionary<string,List<Job>>(StringComparer.OrdinalIgnoreCase);
 foreach(Job j in jobs){string key=j.subcategory??"";List<Job> items;if(!bySection.TryGetValue(key,out items)){sections.Add(key);bySection[key]=items=new List<Job>();}items.Add(j);}
 var arranged=d.sectionOrders.Find(v=>Same(v.task,group));
 if(arranged==null)sections.Sort(StringComparer.CurrentCultureIgnoreCase);
 else sections.Sort(delegate(string a,string b){
 int diff=Rank(arranged.names,a).CompareTo(Rank(arranged.names,b));
 return diff==0?StringComparer.CurrentCultureIgnoreCase.Compare(a,b):diff;
 });
 foreach(string section in sections){
 string sectionId=SectionKey(group,section);
 bool shut=q==""&&hiddenSections.Contains(sectionId);
 var rows=new StackPanel();
 var subset=bySection[section];
 TextBlock small=null;
 Action refreshCounts=delegate{
 int n=Completed(jobs,Done);
 count.Text=n+"/"+jobs.Count;count.Foreground=n==jobs.Count?purple:muted;
 meter.Children.RemoveAt(0);meter.Children.Insert(0,ProjectProgress(n,jobs.Count,color));
 badge.ToolTip=n+" de "+jobs.Count+" concluídas"+(amount>0?" · "+Cash(amount):"");
 if(small!=null)small.Text=Completed(subset,Done)+"/"+subset.Count;
 };
 Action buildRows=delegate{foreach(Job job in subset)rows.Children.Add(Item(job,refreshCounts));};
 if(section!=""||sections.Count>1){
 var strip=new DockPanel{Margin=new Thickness(5,3,0,0)};contents.Children.Add(strip);
 if(section!=""){
 var quick=Icon("\uE710","Novo item em "+section,delegate{Quick(group,section,panel);});quick.FontSize=12;
 DockPanel.SetDock(quick,Dock.Right);strip.Children.Add(quick);
 }
 small=Label(Completed(subset,Done)+"/"+subset.Count,11,muted);
 small.Margin=new Thickness(5,0,8,0);DockPanel.SetDock(small,Dock.Right);strip.Children.Add(small);
 var title=section==""?"Sem subtarefa":section;
 var caption=Chevron(shut,9);
 caption.FontFamily=new FontFamily("Segoe MDL2 Assets");caption.Margin=new Thickness(0,0,8,0);
 var sectionName=new DockPanel();sectionName.Children.Add(caption);sectionName.Children.Add(Label(title,13,muted,true));
 var toggle=Btn("",delegate{
 shut=!shut;
 Remember(group,section,shut);Save();
 Turn(caption,shut);
 FoldMotion(rows,shut,buildRows);
 });
 toggle.ToolTip=title;toggle.Background=Brushes.Transparent;toggle.HorizontalContentAlignment=HorizontalAlignment.Stretch;toggle.Padding=new Thickness(3,3,0,3);
 DragHandle(toggle,strip,new Lane(group,section),title);toggle.Content=sectionName;strip.Children.Add(toggle);}
 else shut=false;
 contents.Children.Add(rows);
 if(shut)rows.Visibility=Visibility.Collapsed;else buildRows();
 }
 if(jobs.Count==0){var create=Btn("＋  Adicionar subtarefa",delegate{Quick(group,"",panel);});create.Foreground=purple;create.FontSize=13;contents.Children.Add(create);}
 };
 if(closed)contents.Visibility=Visibility.Collapsed;else populate();
 }
 if(d.jobs.Count==0&&d.categories.Count==0&&tab!=0){tab=0;Render();return;}
 if(list.Children.Count==0){
 var empty=new StackPanel{Margin=new Thickness(6,13,6,13)};
 var line=Label(q!=""||selectedCat!=null?"Nenhum resultado":tab==2?"Nenhuma tarefa concluída":tab==1?"Tudo em dia":"Por onde começar?",17,green,true);line.HorizontalAlignment=HorizontalAlignment.Center;empty.Children.Add(line);
 var action=Btn(q!=""?"Limpar busca":selectedCat!=null?"Limpar tarefas":tab!=0?"Ver todas":"＋  Criar tarefa",delegate{if(q!="")search.Clear();else if(selectedCat!=null)Filter(null,null);else if(tab!=0){tab=0;Render();}else Quick();});action.Foreground=purple;action.Margin=new Thickness(0,6,0,0);empty.Children.Add(action);if(q==""&&tab==0&&selectedCat==null){var hint=Label("Use Enter para salvar e Esc para cancelar.",12,muted);hint.HorizontalAlignment=HorizontalAlignment.Center;empty.Children.Add(hint);}
 list.Children.Add(Tile(empty,Ink("#5114161D"),14,10));}
 }
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p,IntPtr last,string cls,string text);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr w,IntPtr z,int x,int y,int cx,int cy,uint flags);
 [DllImport("user32.dll")] static extern bool GetCursorPos(out Pt pt);
 [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr w,out RectI r);
 struct Pt{public int X,Y;}
 struct RectI{public int L,T,R,B;}
 IntPtr host;
 HwndSource source;
 int x,y,width,height;
 StackPanel editor=new StackPanel{Visibility=Visibility.Collapsed};
 static IntPtr Desktop(){
 foreach(string cls in new[]{"Progman","WorkerW"}){
 IntPtr w=IntPtr.Zero;
 while((w=FindWindowEx(IntPtr.Zero,w,cls,null))!=IntPtr.Zero){
 var v=FindWindowEx(w,IntPtr.Zero,"SHELLDLL_DefView",null);
 if(v!=IntPtr.Zero && FindWindowEx(v,IntPtr.Zero,"SysListView32",null)!=IntPtr.Zero)return v;
 }}
 return IntPtr.Zero;
 }

 [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr w,ref Pt p);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr w);
 static void Log(string msg){try{File.AppendAllText(Path.Combine(Path.GetTempPath(),"MeuDia35.log"),msg+Environment.NewLine);}catch{}}
 static Screen Target(){
 Screen other=null;
 foreach(var m in Screen.AllScreens){
 if(m.DeviceName.EndsWith(@"\DISPLAY2",StringComparison.OrdinalIgnoreCase))return m;
 if(!m.Primary && other==null)other=m;
 }
 return other??Screen.PrimaryScreen;
 }
 [ComImport,Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Wallpaper {
 void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)]string monitor,[MarshalAs(UnmanagedType.LPWStr)]string path);
 void GetWallpaper([MarshalAs(UnmanagedType.LPWStr)]string monitor,[MarshalAs(UnmanagedType.LPWStr)]out string path);
 void GetMonitorDevicePathAt(uint i,[MarshalAs(UnmanagedType.LPWStr)]out string id);
 void GetMonitorDevicePathCount(out uint n);
 void GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)]string id,out RectI rect);
 void SetBackgroundColor(uint color);
 void GetBackgroundColor(out uint color);
 void SetPosition(int position);
 void GetPosition(out int position);
 }
 Border glass;
 class Pane { public string key; public BitmapSource pixels; }
 Dictionary<string,Pane> frostCache=new Dictionary<string,Pane>();
 DrawingBrush backdropBrush;TranslateTransform offset=new TranslateTransform();
 int cropX=int.MinValue,cropY=int.MinValue;
 void Crop(){
 if(backdropBrush==null||(cropX==x&&cropY==y))return;
 offset.X=-x/dpi;offset.Y=-y/dpi;cropX=x;cropY=y;
 }
 void BindGlass(DrawingGroup scene){
 scene.Freeze();
 Rect bounds=scene.Bounds;backdropBrush=new DrawingBrush(scene){Stretch=Stretch.Fill,ViewboxUnits=BrushMappingMode.Absolute,Viewbox=bounds,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(bounds.Left/dpi,bounds.Top/dpi,bounds.Width/dpi,bounds.Height/dpi),Transform=offset};
 cropX=int.MinValue;Crop();if(UsesWallpaper())glass.Background=backdropBrush;TintDock();
 }
 BitmapSource BlurScreen(BitmapSource wall,System.Drawing.Rectangle screen,int mode,uint bg,System.Drawing.Rectangle bounds){
 double w=wall.PixelWidth,h=wall.PixelHeight;
 if(mode==2){w=bounds.Width;h=bounds.Height;}
 if(mode>=3){double f=mode==3?Math.Min(bounds.Width/w,bounds.Height/h):Math.Max(bounds.Width/w,bounds.Height/h);w*=f;h*=f;}
 double l=bounds.Left+(bounds.Width-w)/2-screen.Left,t=bounds.Top+(bounds.Height-h)/2-screen.Top;
 int sw=screen.Width,sh=screen.Height;
 var area=new Rect(0,0,sw,sh);var v=new DrawingVisual();
 using(var dc=v.RenderOpen()){
 dc.DrawRectangle(new SolidColorBrush(Color.FromRgb((byte)bg,(byte)(bg>>8),(byte)(bg>>16))),null,area);
 if(mode==1){
 var tile=new ImageBrush(wall){TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,w,h)};
 dc.DrawRectangle(tile,null,area);
 }else dc.DrawImage(wall,new Rect(l,t,w,h));
 }
 var small=new RenderTargetBitmap((sw+3)/4,(sh+3)/4,24,24,PixelFormats.Pbgra32);small.Render(v);small.Freeze();
 var layer=new System.Windows.Controls.Image{Source=small,Stretch=Stretch.Fill,Effect=new System.Windows.Media.Effects.BlurEffect{Radius=d.background=="lightGlass"?3.5:8}};
 var size=new Size(small.PixelWidth,small.PixelHeight);layer.Measure(size);layer.Arrange(new Rect(new Point(0,0),size));layer.UpdateLayout();
 var result=new RenderTargetBitmap(small.PixelWidth,small.PixelHeight,96,96,PixelFormats.Pbgra32);result.Render(layer);result.Freeze();return result;
 }
 void Frost(){
 if(!UsesWallpaper()&&!d.dockEnabled)return;
 try{
 var scene=new DrawingGroup();var next=new Dictionary<string,Pane>();var images=new Dictionary<string,BitmapImage>();
 bool changed=false;
 var api=(Wallpaper)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD")));
 try{
 uint count,bg;int mode;api.GetMonitorDevicePathCount(out count);api.GetPosition(out mode);api.GetBackgroundColor(out bg);
 using(var dc=scene.Open()){
 for(uint i=0;i<count;i++){
 string id,path;RectI r;api.GetMonitorDevicePathAt(i,out id);api.GetMonitorRECT(id,out r);api.GetWallpaper(id,out path);
 if(String.IsNullOrEmpty(path))api.GetWallpaper(null,out path);
 var screen=System.Drawing.Rectangle.FromLTRB(r.L,r.T,r.R,r.B);
 if(screen.Width<=0||screen.Height<=0)continue;
 var bounds=mode==5?System.Windows.Forms.SystemInformation.VirtualScreen:screen;
 string key=path+"|"+(File.Exists(path)?File.GetLastWriteTimeUtc(path).Ticks:0)+"|"+screen+"|"+mode+"|"+bounds+"|"+bg;
 Pane pane;
 if(!frostCache.TryGetValue(id,out pane)||pane.key!=key){
 changed=true;pane=new Pane{key=key};
 if(File.Exists(path)){
 BitmapImage img;
 if(!images.TryGetValue(path,out img)){
 img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.CreateOptions=BitmapCreateOptions.IgnoreImageCache;img.UriSource=new Uri(path,UriKind.Absolute);img.EndInit();img.Freeze();images[path]=img;}
 pane.pixels=BlurScreen(img,screen,mode,bg,bounds);
 }}
 next[id]=pane;
 var box=new Rect(screen.Left,screen.Top,screen.Width,screen.Height);
 if(pane.pixels!=null)dc.DrawImage(pane.pixels,box);else dc.DrawRectangle(new SolidColorBrush(Color.FromRgb((byte)bg,(byte)(bg>>8),(byte)(bg>>16))),null,box);
 }}}
 finally{Marshal.ReleaseComObject(api);}
 if(next.Count==0)throw new IOException("Nenhum monitor disponível");
 if(changed||next.Count!=frostCache.Count||backdropBrush==null){BindGlass(scene);frostCache=next;}else Crop();
 }catch(Exception ex){if(backdropBrush==null&&UsesWallpaper())glass.Background=Ink("#C61C1F29");Log("Fundo translúcido: "+ex.GetType().Name);}
 }
 void Locate(bool restore){
 var m=Target();if(restore)foreach(var mon in Screen.AllScreens)if(mon.DeviceName==d.screen)m=mon;var r=m.WorkingArea;
 bool saved=restore && d.screen==m.DeviceName;
 int left=r.Left+(saved?(int)d.x:28),top=r.Top+(saved?(int)d.y:28);
 Move(Math.Max(r.Left,Math.Min(left,r.Right-width)),Math.Max(r.Top,Math.Min(top,r.Bottom-height)));
 Frost(); Log("Janela "+width+" x "+height+" · monitor "+m.DeviceName+" area "+r+" painel "+x+","+y+" visivel="+IsWindowVisible(source.Handle));
 if(!IsWindowVisible(source.Handle))throw new Exception("O Windows ocultou o painel. Verifique se os ícones da área de trabalho estão visíveis.");
 }
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr w,int command);
 // A constant-alpha, noninteractive child of Explorer. No desktop capture or render loop.
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern IntPtr CreateWindowEx(uint ex,string cls,string title,uint style,int x,int y,int width,int height,IntPtr parent,IntPtr menu,IntPtr module,IntPtr param);
 [DllImport("user32.dll",SetLastError=true)] static extern bool SetLayeredWindowAttributes(IntPtr handle,uint color,byte opacity,uint flags);
 [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr handle);
 // Paint the penumbra with eight frozen gradients. Moving the panel only moves
 // the backing window, without filtering or re-rendering its live contents.
 class PanelShadow:FrameworkElement{
 const double span=62;
 static readonly Brush[] edges=BuildEdges();
 static Brush[] BuildEdges(){
 var ramps=new GradientStopCollection();
 for(int i=0;i<=62;i++){
 double distance=i-24;
 double alpha=.52/(1+Math.Exp(distance/8))+.22/(1+Math.Exp((distance+1)/2.5));
 ramps.Add(new GradientStop(Color.FromArgb(i==62?(byte)0:(byte)Math.Round(255*alpha),0,0,0),i/span));
 }
 ramps.Freeze();
 var brushes=new Brush[9];
 for(int y=0;y<3;y++)for(int x=0;x<3;x++){
 int n=y*3+x;
 var center=new Point(x==0?1:0,y==0?1:0);
 if(n==4)brushes[n]=new SolidColorBrush(ramps[0].Color);
 else if(x==1||y==1){
 var end=new Point(x==1?center.X:1-center.X,y==1?center.Y:1-center.Y);
 brushes[n]=new LinearGradientBrush(ramps,center,end);
 }else brushes[n]=new RadialGradientBrush(ramps){Center=center,GradientOrigin=center,RadiusX=1,RadiusY=1};
 brushes[n].Freeze();
 }
 return brushes;
 }
 public PanelShadow(){IsHitTestVisible=false;RenderOptions.SetEdgeMode(this,EdgeMode.Aliased);}
 protected override void OnRender(DrawingContext dc){
 if(RenderSize.Width<2*span||RenderSize.Height<2*span)return;
 double[] xs={0,span,RenderSize.Width-span,RenderSize.Width};
 double[] ys={0,span,RenderSize.Height-span,RenderSize.Height};
 for(int row=0;row<3;row++)for(int col=0;col<3;col++){
 dc.DrawRectangle(edges[row*3+col],null,new Rect(xs[col],ys[row],xs[col+1]-xs[col],ys[row+1]-ys[row]));
 }
 }
 }
 HwndSource shadowWindow;
 void ClearShadow(){
 if(shadowWindow!=null&&!shadowWindow.IsDisposed)shadowWindow.Dispose();
 shadowWindow=null;
 }
 void PositionShadow(){
 if(d.shadow==0){ClearShadow();return;}
 if(source==null||source.IsDisposed||host==IntPtr.Zero)return;
 try{
 int pad=(int)Math.Round(38*dpi);
 var p=new Pt{X=x-pad,Y=y-pad+(int)Math.Round(7*dpi)};
 if(!ScreenToClient(host,ref p))return;
 int w=width+2*pad,h=height+2*pad;
 if(shadowWindow==null||shadowWindow.IsDisposed){
 var settings=new HwndSourceParameters("Meu Dia - Sombra",w,h){
 ParentWindow=host,WindowStyle=0x48000000,ExtendedWindowStyle=0x08000020,UsesPerPixelTransparency=true
 };
 shadowWindow=new HwndSource(settings);
 shadowWindow.SizeToContent=SizeToContent.Manual;
 shadowWindow.CompositionTarget.BackgroundColor=Colors.Transparent;
 shadowWindow.RootVisual=new PanelShadow();
 Log("Sombra do painel "+d.shadow+"%");
 }
 var visual=(PanelShadow)shadowWindow.RootVisual;
 double opacity=d.shadow/100.0;
 if(visual.Opacity!=opacity)visual.Opacity=opacity;
 if(!SetWindowPos(shadowWindow.Handle,source.Handle,p.X,p.Y,w,h,0x50))ClearShadow();
 }catch(Exception e){ClearShadow();Log("Sombra: "+e.Message);}
 }
 static readonly int[] shadowSteps={0,45,75,100};
 void ShadowMenu(ContextMenu menu){
 var options=new MenuItem{Header="Sombra do painel"};
 string[] names={"Desligada","Suave","Difusa","Intensa"};
 for(int i=0;i<names.Length;i++){
 int value=shadowSteps[i];
 var choice=new MenuItem{Header=names[i],IsChecked=d.shadow==value};
 choice.Click+=delegate{
 d.shadow=value;PositionShadow();Save();
 foreach(MenuItem entry in options.Items)entry.IsChecked=entry==choice;
 };
 options.Items.Add(choice);
 }
 menu.Items.Insert(5,options);
 }
 // Black must be literal. SS_BLACKRECT uses the user's COLOR_WINDOWFRAME instead.
 const string dimClass="MeuDia.BlackLayer";
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct ShadeClass{
 public uint style;
 public IntPtr proc;
 public int classBytes,windowBytes;
 public IntPtr instance,icon,cursor,brush;
 public string menu,name;
 }
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern ushort RegisterClass(ref ShadeClass wc);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr DefWindowProc(IntPtr hwnd,uint msg,IntPtr w,IntPtr l);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr GetModuleHandle(string name);
 [DllImport("gdi32.dll")]static extern IntPtr GetStockObject(int id);
 delegate IntPtr ShadeProc(IntPtr hwnd,uint msg,IntPtr w,IntPtr l);
 static readonly ShadeProc shadeProc=DefWindowProc;
 static ushort dimAtom;
 static IntPtr NewShade(IntPtr parent){
 var instance=GetModuleHandle(null);
 if(dimAtom==0){
 var wc=new ShadeClass{name=dimClass,instance=instance,brush=GetStockObject(4),proc=Marshal.GetFunctionPointerForDelegate(shadeProc)};
 dimAtom=RegisterClass(ref wc);
 if(dimAtom==0){Log("Registro da camada: "+Marshal.GetLastWin32Error());return IntPtr.Zero;}
 }
 // NOACTIVATE, LAYERED, TRANSPARENT, CHILD, DISABLED.
 return CreateWindowEx(0x08080020,dimClass,"Meu Dia - Foco",0x48000000,0,0,1,1,parent,IntPtr.Zero,instance,IntPtr.Zero);
 }
 readonly Dictionary<string,IntPtr> shades=new Dictionary<string,IntPtr>(StringComparer.OrdinalIgnoreCase);
 Window dimWindow;
 MonitorDim DimFor(string id){
 var setting=d.monitors.Find(m=>m!=null&&Same(id,m.id));
 if(setting==null){
 setting=new MonitorDim{id=id,level=d.desktopDim==0?14:d.desktopDim,enabled=d.desktopDim>0};
 d.monitors.Add(setting);
 }
 if(setting.level<1||setting.level>100)setting.level=14;
 return setting;
 }
 void RemoveShade(string id){
 IntPtr layer;
 if(shades.TryGetValue(id,out layer)){DestroyWindow(layer);shades.Remove(id);}
 }
 void ClearShade(){
 foreach(var layer in shades.Values)DestroyWindow(layer);
 shades.Clear();
 }
 bool PlaceShade(MonitorDim setting,System.Drawing.Rectangle bounds,bool reposition){
 if(!setting.enabled){RemoveShade(setting.id);return true;}
 if(host==IntPtr.Zero)return false;
 IntPtr layer;
 if(!shades.TryGetValue(setting.id,out layer)){
 layer=NewShade(host);
 if(layer==IntPtr.Zero)return false;
 shades[setting.id]=layer;reposition=true;
 }
 byte alpha=(byte)Math.Round(setting.level*255.0/100);
 if(!SetLayeredWindowAttributes(layer,0,alpha,2)){RemoveShade(setting.id);return false;}
 if(!reposition)return true;
 var icons=FindWindowEx(host,IntPtr.Zero,"SysListView32",null);
 var p=new Pt{X=bounds.Left,Y=bounds.Top};
 if(icons==IntPtr.Zero||!ScreenToClient(host,ref p)){RemoveShade(setting.id);return false;}
 var above=GetWindow(icons,3);
 if(!SetWindowPos(layer,above==layer?IntPtr.Zero:above,p.X,p.Y,bounds.Width,bounds.Height,above==layer?0x54u:0x50u)){
 RemoveShade(setting.id);return false;
 }
 Log("Foco preto "+setting.id+" "+setting.level+"% "+bounds);
 return true;
 }
 void ApplyShade(){
 var stale=new HashSet<string>(shades.Keys,StringComparer.OrdinalIgnoreCase);
 foreach(var screen in Screen.AllScreens){
 stale.Remove(screen.DeviceName);
 if(!PlaceShade(DimFor(screen.DeviceName),screen.Bounds,true))Log("Falha ao aplicar foco em "+screen.DeviceName);
 }
 foreach(string id in stale)RemoveShade(id);
 }
 void MaintainDesktop(){
 KeepClickable(source);KeepClickable(launcher);
 if(shadowWindow!=null&&!shadowWindow.IsDisposed&&!source.IsDisposed&&GetWindow(source.Handle,2)!=shadowWindow.Handle)PositionShadow();
 if(shades.Count==0)return;
 var icons=FindWindowEx(host,IntPtr.Zero,"SysListView32",null);
 if(icons==IntPtr.Zero)return;
 var next=icons;
 for(int i=0;i<shades.Count;i++){
 next=GetWindow(next,3);
 if(!shades.ContainsValue(next)){ApplyShade();break;}
 }
 }
 static readonly ControlTemplate sliderSkin=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
 <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Slider'>
 <Grid Height='28' Background='Transparent'>
 <Border Height='5' Background='#393943' CornerRadius='3' Margin='5,0'/>
 <Track x:Name='PART_Track'>
 <Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Height='5' Background='{Binding Foreground,RelativeSource={RelativeSource AncestorType=Slider}}' CornerRadius='3'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
 <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.IncreaseRepeatButton>
 <Track.Thumb><Thumb Width='16' Height='16' Cursor='Hand'><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse Fill='#E9FFF9' Stroke='{Binding Foreground,RelativeSource={RelativeSource AncestorType=Slider}}' StrokeThickness='3'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
 </Track></Grid></ControlTemplate>");
 static bool ReadPercent(string text,out int value){
 return int.TryParse(text.Trim().TrimEnd('%'),NumberStyles.None,CultureInfo.InvariantCulture,out value)&&value>=1&&value<=100;
 }
 Border DimRow(Screen screen){
 var pref=DimFor(screen.DeviceName);
 string label="Monitor "+screen.DeviceName.Replace(@"\\.\DISPLAY","");
 var panel=new StackPanel();
 var heading=new StackPanel{Orientation=Orientation.Horizontal};
 heading.Children.Add(Label(label,15,green,true));
 var details=Label(screen.Bounds.Width+" × "+screen.Bounds.Height,12,muted);
 details.Margin=new Thickness(10,0,0,0);heading.Children.Add(details);
 var toggle=Btn("",delegate{},false,9);toggle.FontSize=12;toggle.Width=84;
 Row(panel,heading,toggle);
 var slider=new Slider{Foreground=beam,Minimum=1,Maximum=100,Value=pref.level,TickFrequency=1,SmallChange=1,LargeChange=10,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,Template=sliderSkin,Cursor=System.Windows.Input.Cursors.Hand};
 System.Windows.Automation.AutomationProperties.SetName(slider,label+" · Escurecimento");
 var field=new Grid{Width=68,Height=32,Margin=new Thickness(12,0,0,0)};
 var percentButton=Btn("",delegate{},false,8);percentButton.Margin=new Thickness(0);percentButton.FontWeight=FontWeights.SemiBold;percentButton.Foreground=green;
 percentButton.ToolTip="Clique para digitar de 1 a 100";
 var input=new TextBox{Foreground=green,CaretBrush=purple,Background=Ink("#15151D"),BorderBrush=Ink("#9481FF"),MaxLength=4,VerticalContentAlignment=VerticalAlignment.Center,TextAlignment=TextAlignment.Center,Visibility=Visibility.Collapsed};
 System.Windows.Automation.AutomationProperties.SetName(input,label+" · Porcentagem de 1 a 100");
 field.Children.Add(percentButton);field.Children.Add(input);Row(panel,slider,field);
 Action paint=delegate{
 toggle.Content=pref.enabled?"Ligado":"Desligado";toggle.Foreground=pref.enabled?purple:muted;
 toggle.Background=Ink(pref.enabled?"#193C36":"#30313B");
 slider.Opacity=pref.enabled?1:.52;
 percentButton.Content=pref.level+"%";
 };
 Action apply=delegate{
 if(!PlaceShade(pref,screen.Bounds,false)){
 pref.enabled=false;status.Text="Não foi possível ajustar "+label+".";
 }
 paint();saveTimer.Stop();saveTimer.Start();
 };
 Action<int> change=value=>{
 if((int)slider.Value!=value)slider.Value=value;
 else{pref.level=value;pref.enabled=true;apply();}
 };
 Action<bool> finish=accept=>{
 if(input.Visibility!=Visibility.Visible)return;
 int value=0;
 bool valid=accept&&ReadPercent(input.Text,out value);
 input.Visibility=Visibility.Collapsed;percentButton.Visibility=Visibility.Visible;
 if(valid)change(value);
 };
 percentButton.Click+=delegate{
 input.Text=pref.level.ToString();input.BorderBrush=Ink("#9481FF");
 percentButton.Visibility=Visibility.Collapsed;input.Visibility=Visibility.Visible;input.Focus();input.SelectAll();
 };
 input.LostKeyboardFocus+=delegate{finish(true);};
 input.KeyDown+=(o,e)=>{
 if(e.Key==System.Windows.Input.Key.Escape){e.Handled=true;finish(false);percentButton.Focus();}
 if(e.Key==System.Windows.Input.Key.Enter){
 e.Handled=true;int v;
 if(!ReadPercent(input.Text,out v)){input.BorderBrush=Ink("#FF8B93");input.SelectAll();return;}
 finish(true);percentButton.Focus();
 }
 };
 slider.ValueChanged+=delegate{pref.level=(int)Math.Round(slider.Value);pref.enabled=true;apply();};
 toggle.Click+=delegate{pref.enabled=!pref.enabled;apply();};
 paint();
 var card=Tile(panel,Ink("#22232D"),14,14);card.Margin=new Thickness(0,0,0,10);return card;
 }
 Border DimPanel(Window win){
 var panel=new StackPanel();
 var heading=Label("Escurecer área de trabalho",19,green,true);
 heading.Cursor=System.Windows.Input.Cursors.SizeAll;
 heading.MouseLeftButtonDown+=delegate{win.DragMove();};
 Row(panel,heading,Icon("\uE711","Fechar",delegate{win.Close();}));
 var hint=Label("Arraste ou clique na porcentagem para digitar de 1 a 100.",12,muted);
 hint.Margin=new Thickness(0,0,0,17);panel.Children.Add(hint);
 var cards=new StackPanel();
 var screens=Screen.AllScreens;
 Array.Sort(screens,(a,b)=>String.CompareOrdinal(a.DeviceName,b.DeviceName));
 foreach(var screen in screens)cards.Children.Add(DimRow(screen));
 var scroll=new ScrollViewer{Content=cards,MaxHeight=Math.Max(125,SystemParameters.WorkArea.Height-225),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
 panel.Children.Add(scroll);
 var close=Btn("Concluir",delegate{win.Close();},false,10);
 close.Background=Spectrum();close.Foreground=Ink("#06110B");close.Padding=new Thickness(18,8,18,8);
 var reset=Btn("Desligar em todos",delegate{
 foreach(var screen in screens)DimFor(screen.DeviceName).enabled=false;
 ClearShade();Save();win.Content=DimPanel(win);
 },false,10);reset.HorizontalAlignment=HorizontalAlignment.Left;
 Row(panel,reset,close);
 var frame=Tile(panel,Ink("#15151D"),20,20);
 frame.BorderBrush=Ink("#363541");frame.BorderThickness=new Thickness(1);
 System.Windows.Documents.TextElement.SetFontFamily(frame,new FontFamily("Segoe UI"));
 System.Windows.Documents.TextElement.SetFontSize(frame,13);
 return frame;
 }
 void ShowDimming(){
 if(dimWindow!=null){dimWindow.Activate();return;}
 var win=new Window{Title="Meu Dia · Escurecimento",Width=420,SizeToContent=SizeToContent.Height,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.Manual};
 var area=Screen.FromPoint(new System.Drawing.Point(x+width/2,y+height/2)).WorkingArea;
 win.Left=(area.Left+(area.Width-win.Width*dpi)/2)/dpi;
 win.Top=(area.Top+Math.Max(0,(area.Height-420*dpi)/2))/dpi;
 win.Content=DimPanel(win);
 win.PreviewKeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Escape&&!(e.OriginalSource is TextBox))win.Close();};
 win.Closed+=delegate{dimWindow=null;Save();};
 dimWindow=win;win.Show();win.Activate();
 }
 void DimMenu(ContextMenu menu){
 menu.Items.Insert(4,Command("Escurecer área de trabalho…",ShowDimming));
 }
 void KeepClickable(HwndSource window){
 // The Explorer icon list can move above the gadget after a desktop refresh.
 // Raise only within the desktop parent, never above application windows.
 if(window==null||window.IsDisposed||host==IntPtr.Zero)return;
 var icons=FindWindowEx(host,IntPtr.Zero,"SysListView32",null);
 if(icons==IntPtr.Zero)return;
 for(var w=GetWindow(window.Handle,3);w!=IntPtr.Zero;w=GetWindow(w,3)){
 if(w!=icons)continue;
 SetWindowPos(window.Handle,IntPtr.Zero,0,0,0,0,0x13);
 break;
 }
 }
 void Move(int left,int top){
 var p=new Pt{X=left,Y=top};RectI r;
 if(!ScreenToClient(host,ref p)||!GetClientRect(host,out r))throw new Exception("Área de trabalho indisponível.");
 if(p.X+width<=0||p.Y+height<=0||p.X>=r.R||p.Y>=r.B)throw new Exception("Monitor fora da área do Explorer.");
 bool first=!IsWindowVisible(source.Handle);x=left;y=top;Crop();
 if(!SetWindowPos(source.Handle,IntPtr.Zero,p.X,p.Y,0,0,first?0x51u:0x15u))throw new Exception("Falha ao posicionar o painel.");
 PositionShadow();
 }
 System.Windows.Forms.NotifyIcon tray;
 static string current=System.Reflection.Assembly.GetExecutingAssembly().Location;
 // The launcher is a second desktop surface on the existing WPF dispatcher.
 HwndSource launcher;
 const double Slot=56;
 const int MaxApps=18;
 double dockScale=1;
 readonly List<DockItem> launchers=new List<DockItem>();
 class DockItem{
 public ScaleTransform zoom=new ScaleTransform();
 public TranslateTransform lift=new TranslateTransform(),shift=new TranslateTransform();
 public Border marker=new Border{Width=14,Height=3,CornerRadius=new CornerRadius(1.5),Background=Ink("#9782FA"),Opacity=0,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,2)};
 public double target,current;
 }
 bool animatingDock;
 double pointerX=double.NaN;
 long lastFrame;
 void StopDockMotion(){
 if(animatingDock)CompositionTarget.Rendering-=DockFrame;
 animatingDock=false;lastFrame=0;
 }
 void AimDock(double pointer){
 if(dragIndex>=0)return;
 if(Math.Abs(pointer-pointerX)<.4)return;
 pointerX=pointer;
 for(int i=0;i<launchers.Count;i++){
 double distance=Math.Abs(pointer-(i+.5)*Slot)/Slot;
 launchers[i].target=distance>=1.65?0:.5+.5*Math.Cos(distance*Math.PI/1.65);
 }
 if(!animatingDock){animatingDock=true;CompositionTarget.Rendering+=DockFrame;}
 }
 void DockFrame(object sender,EventArgs args){
 long now=System.Diagnostics.Stopwatch.GetTimestamp();
 double seconds=lastFrame==0?.016:(double)(now-lastFrame)/System.Diagnostics.Stopwatch.Frequency;
 lastFrame=now;
 double mix=SystemParameters.ClientAreaAnimation?1-Math.Exp(-seconds*22):1;
 bool moving=false;
 foreach(var item in launchers){
 double value=item.current+(item.target-item.current)*mix;
 if(Math.Abs(item.target-value)<.002)value=item.target;else moving=true;
 if(item.current==value)continue;
 item.current=value;
 item.zoom.ScaleX=item.zoom.ScaleY=1+.34*value;
 item.lift.Y=-12*value;
 item.marker.Opacity=Math.Max(0,(value-.4)/.6);
 }
 if(!moving)StopDockMotion();
 }
 Screen DockScreen(){
 Screen first=null;
 foreach(var m in Screen.AllScreens){
 if(Same(m.DeviceName,d.dockScreen))return m;
 if(m.DeviceName.EndsWith(@"\DISPLAY1",StringComparison.OrdinalIgnoreCase))first=m;
 }
 return first??Screen.PrimaryScreen;
 }
 void DefaultApps(){
 if(d.dockApps!=null){
 d.dockApps.RemoveAll(a=>!AppPath(a));
 if(d.dockApps.Count>MaxApps)d.dockApps.RemoveRange(MaxApps,d.dockApps.Count-MaxApps);
 return;
 }
 d.dockApps=new List<string>();
 string win=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
 string sys=Environment.GetFolderPath(Environment.SpecialFolder.System);
 foreach(string path in new[]{Path.Combine(win,"explorer.exe"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"Microsoft\Edge\Application\msedge.exe"),Path.Combine(sys,"notepad.exe"),Path.Combine(sys,"calc.exe")})
 if(File.Exists(path))d.dockApps.Add(path);
 }
 static bool AppPath(string path){
 if(String.IsNullOrWhiteSpace(path)||path.Length<4||path[1]!=':'||!Path.IsPathRooted(path))return false;
 string ext=Path.GetExtension(path);
 return Same(ext,".exe")||Same(ext,".lnk");
 }
 string AppName(string path){
 string n=Path.GetFileNameWithoutExtension(path);
 switch(n.ToLowerInvariant()){
 case "explorer":return "Explorador de Arquivos";
 case "msedge":return "Microsoft Edge";
 case "notepad":return "Bloco de Notas";
 case "calc":return "Calculadora";
 default:return n;
 }
 }
 readonly Dictionary<string,BitmapSource> appImages=new Dictionary<string,BitmapSource>(StringComparer.OrdinalIgnoreCase);
 // Simple vector artwork for the three legacy Windows icons that alias at small sizes.
 static FrameworkElement UtilityIcon(string name){
 var canvas=new Canvas{Width=36,Height=36};
 Action<double,double,double,double,double,string> block=(x,y,w,h,r,c)=>{
 var piece=new Border{Width=w,Height=h,CornerRadius=new CornerRadius(r),Background=Ink(c)};
 Canvas.SetLeft(piece,x);Canvas.SetTop(piece,y);canvas.Children.Add(piece);
 };
 if(name=="explorer"){
 block(1,5,16,12,3,"#F7AC40");block(1,8,34,23,4,"#F7AC40");
 block(4,11,28,14,2,"#FFE5A4");block(1,14,34,18,4,"#FFD05A");
 block(10,26,16,6,2,"#4781D0");block(13,26,10,3,1,"#84BAEA");
 }else if(name=="notepad"){
 block(5,3,27,31,5,"#479DC0");block(4,3,27,29,4,"#A1DEEF");
 block(4,6,27,5,0,"#68BFDE");
 for(int i=0;i<4;i++)block(8+6*i,1,2,7,1.2,"#34637B");
 for(int i=0;i<3;i++)block(9,15+5*i,i==2?11:17,2,1,"#427C9C");
 }else{
 block(4,1,28,34,6,"#7165D6");block(8,5,20,8,2,"#262345");
 for(int i=0;i<3;i++)for(int k=0;k<3;k++)block(8+k*8,16+i*6,4,4,1.5,k==2?"#FFD079":"#C7BFFF");
 }
 return canvas;
 }
 FrameworkElement AppImage(string path){
 if(Same(path,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe")))return UtilityIcon("explorer");
 string system=Environment.GetFolderPath(Environment.SpecialFolder.System);
 if(Same(path,Path.Combine(system,"notepad.exe")))return UtilityIcon("notepad");
 if(Same(path,Path.Combine(system,"calc.exe")))return UtilityIcon("calc");
 try{
 BitmapSource bitmap;
 if(!appImages.TryGetValue(path,out bitmap)){
 using(var icon=System.Drawing.Icon.ExtractAssociatedIcon(path)){
 if(icon==null)throw new IOException();
 bitmap=Imaging.CreateBitmapSourceFromHIcon(icon.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
 bitmap.Freeze();appImages[path]=bitmap;
 }}
 var image=new System.Windows.Controls.Image{Source=bitmap,Width=32,Height=32,SnapsToDevicePixels=true};
 RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);return image;
 }catch(Exception){ }
 var fallback=Label("\uE8A5",25,green);fallback.FontFamily=new FontFamily("Segoe MDL2 Assets");return fallback;
 }
 void Launch(string path){
 try{
 if(!AppPath(path)||!File.Exists(path))throw new FileNotFoundException();
 using(var process=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(path)})){}
 }catch(Exception){MessageBox.Show("Não foi possível abrir "+AppName(path)+". Confira se o atalho ainda existe.","Meu Dia");}
 }
 // The dock uses the same frozen wallpaper drawing as the task panel, cropped to its own monitor.
 Border dockGlass,insertGuide;
 Rect dockCrop;
 void TintDock(){
 if(dockGlass==null)return;
 if(backdropBrush==null||dockCrop.IsEmpty||dockCrop.Width<=0){dockGlass.Background=Ink("#272638");return;}
 dockGlass.Background=new DrawingBrush(backdropBrush.Drawing){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=dockCrop,Stretch=Stretch.Fill};
 }
 bool Reorder(string path,int target){
 int old=d.dockApps.IndexOf(path);
 if(old<0||target<0||target>=d.dockApps.Count||target==old)return false;
 d.dockApps.RemoveAt(old);d.dockApps.Insert(target,path);return true;
 }
 int AddPaths(IEnumerable<string> files,int index){
 int added=0;
 foreach(string path in files){
 if(d.dockApps.Count>=MaxApps)break;
 if(!AppPath(path)||Same(path,current)||d.dockApps.Exists(a=>Same(a,path))||!File.Exists(path))continue;
 d.dockApps.Insert(Math.Min(index+added,d.dockApps.Count),path);added++;
 }
 return added;
 }
 static int Insertion(double x,int count){
 return Math.Max(0,Math.Min(count,(int)Math.Floor(x/Slot+.5)));
 }
 int dragIndex=-1,dragDestination=-1;
 void ShiftNeighbors(int from,int to){
 for(int n=0;n<d.dockApps.Count;n++){
 if(n==from)continue;
 double x=n>from&&n<=to?-Slot:n<from&&n>=to?Slot:0;
 launchers[n].shift.BeginAnimation(TranslateTransform.XProperty,Ease(x,145));
 }
 }
 void WireReorder(Button button,StackPanel row,string app,int index){
 Point start=new Point();
 var icon=launchers[index];
 button.PreviewMouseLeftButtonDown+=(o,e)=>{start=e.GetPosition(row);};
 button.PreviewMouseMove+=(o,e)=>{
 if(!button.IsMouseCaptured||e.LeftButton!=System.Windows.Input.MouseButtonState.Pressed)return;
 Point pt=e.GetPosition(row);
 if(dragIndex<0){
 if(Math.Abs(pt.X-start.X)<SystemParameters.MinimumHorizontalDragDistance&&Math.Abs(pt.Y-start.Y)<SystemParameters.MinimumVerticalDragDistance)return;
 dragIndex=index;dragDestination=index;StopDockMotion();pointerX=double.NaN;
 for(int i=0;i<launchers.Count;i++){
 var slot=launchers[i];slot.target=slot.current=0;
 slot.zoom.ScaleX=slot.zoom.ScaleY=i==index?1.18:1;
 slot.lift.Y=i==index?-10:0;slot.marker.Opacity=0;
 }
 Panel.SetZIndex(button,5);button.Cursor=System.Windows.Input.Cursors.SizeWE;
 ToolTipService.SetIsEnabled(button,false);
 icon.shift.BeginAnimation(TranslateTransform.XProperty,null);
 }
 if(dragIndex!=index)return;
 double dx=Math.Max(-index*Slot,Math.Min((d.dockApps.Count-1-index)*Slot,pt.X-start.X));
 icon.shift.X=dx;
 int target=(int)Math.Round(index+dx/Slot);
 if(target!=dragDestination){dragDestination=target;ShiftNeighbors(index,target);}
 e.Handled=true;
 };
 Action reset=delegate{
 dragIndex=dragDestination=-1;
 Panel.SetZIndex(button,0);button.Cursor=System.Windows.Input.Cursors.Hand;
 ToolTipService.SetIsEnabled(button,true);
 icon.zoom.ScaleX=icon.zoom.ScaleY=1;icon.lift.Y=0;
 var home=Ease(0,150);home.From=icon.shift.X;home.FillBehavior=FillBehavior.Stop;
 icon.shift.X=0;icon.shift.BeginAnimation(TranslateTransform.XProperty,home);
 ShiftNeighbors(index,index);
 };
 button.PreviewMouseLeftButtonUp+=(o,e)=>{
 if(dragIndex!=index)return;
 e.Handled=true;
 Point pt=e.GetPosition(row);
 int target=dragDestination;
 reset();button.ReleaseMouseCapture();
 if(pt.Y>=-28&&pt.Y<=row.ActualHeight+6&&pt.X>=0&&pt.X<=row.ActualWidth&&Reorder(app,target))DockChanged();
 };
 button.LostMouseCapture+=delegate{if(dragIndex==index)reset();};
 }
 // Accept only Explorer's file list. Pin a reference, never move or launch the source.
 string[] DropPaths(IDataObject data){
 if(data==null||d.dockApps.Count>=MaxApps)return null;
 try{
 if(!data.GetDataPresent(DataFormats.FileDrop,false))return null;
 var files=data.GetData(DataFormats.FileDrop,false) as string[];
 if(files==null||files.Length>512)return null;
 foreach(string fileName in files){
 if(AppPath(fileName)&&!Same(fileName,current)&&!d.dockApps.Exists(p=>Same(p,fileName)))return files;
 }
 }catch(Exception ex){Log("Arraste: "+ex.GetType().Name);}
 return null;
 }
 static DragDropEffects AllowedEffect(DragDropEffects allowed){
 if((allowed&DragDropEffects.Link)!=0)return DragDropEffects.Link;
 return allowed&DragDropEffects.Copy;
 }
 void InsertCue(int index){
 insertGuide.Visibility=index<0?Visibility.Collapsed:Visibility.Visible;
 if(index>=0)insertGuide.Margin=new Thickness(10+index*Slot,0,0,16);
 }
 void WireDrop(Grid box,StackPanel row){
 box.AllowDrop=row.AllowDrop=true;
 string[] pending=null;
 DragEventHandler preview=(o,e)=>{
 e.Handled=true;
 if(e.RoutedEvent==DragDrop.PreviewDragEnterEvent||pending==null)pending=DropPaths(e.Data);
 e.Effects=pending==null?DragDropEffects.None:AllowedEffect(e.AllowedEffects);
 InsertCue(e.Effects==DragDropEffects.None?-1:Insertion(e.GetPosition(row).X,d.dockApps.Count));
 };
 box.PreviewDragEnter+=preview;box.PreviewDragOver+=preview;
 box.PreviewDragLeave+=(o,e)=>{pending=null;InsertCue(-1);};
 box.PreviewDrop+=(o,e)=>{
 e.Handled=true;pending=null;InsertCue(-1);
 var paths=DropPaths(e.Data);
 e.Effects=paths==null?DragDropEffects.None:AllowedEffect(e.AllowedEffects);
 if(e.Effects==DragDropEffects.None)return;
 int index=Insertion(e.GetPosition(row).X,d.dockApps.Count);
 if(AddPaths(paths,index)==0){e.Effects=DragDropEffects.None;return;}
 Save();box.Dispatcher.BeginInvoke(new Action(RefreshDock));
 };
 }
 void DisposeDock(){
 StopDockMotion();
 if(launcher!=null&&!launcher.IsDisposed)launcher.Dispose();
 launcher=null;dockGlass=insertGuide=null;
 }
 void DockChanged(){
 Save();RefreshDock();
 }
 void AddApp(){
 if(busy)return;
 busy=true;
 try{
 var picker=new Microsoft.Win32.OpenFileDialog{Title="Adicionar aplicativos ao dock",Filter="Programas e atalhos (*.exe;*.lnk)|*.exe;*.lnk",DereferenceLinks=false,Multiselect=true,CheckFileExists=true};
 if(picker.ShowDialog()!=true)return;
 if(AddPaths(picker.FileNames,d.dockApps.Count)>0){d.dockEnabled=true;DockChanged();}
 else MessageBox.Show("Escolha um programa ou atalho local que ainda não esteja no dock. Limite de "+MaxApps+" ícones.","Meu Dia");
 }catch(Exception ex){MessageBox.Show(ex.Message,"Meu Dia");}
 finally{busy=false;}
 }
 void MoveApp(string path,int step){
 int index=d.dockApps.IndexOf(path);
 if(Reorder(path,index+step))DockChanged();
 }
 MenuItem Command(string name,Action action,bool enabled=true){
 var entry=new MenuItem{Header=name,IsEnabled=enabled};
 entry.Click+=delegate{action();};return entry;
 }
 void DockOptions(ItemsControl menu){
 var toggle=Command("Mostrar dock",delegate{d.dockEnabled=!d.dockEnabled;DockChanged();});
 toggle.IsChecked=d.dockEnabled;menu.Items.Add(toggle);
 menu.Items.Add(Command("Adicionar aplicativos…",AddApp));
 var displays=new MenuItem{Header="Monitor do dock"};
 foreach(var screen in Screen.AllScreens){
 var monitor=screen;
 var option=Command("Monitor "+monitor.DeviceName.Replace(@"\\.\DISPLAY",""),delegate{d.dockScreen=monitor.DeviceName;DockChanged();});
 option.IsChecked=Same(monitor.DeviceName,DockScreen().DeviceName);displays.Items.Add(option);
 }
 menu.Items.Add(displays);
 }
 void RegisterDock(ContextMenu menu){
 DefaultApps();
 var options=new MenuItem{Header="Dock"};
 menu.Opened+=delegate{options.Items.Clear();DockOptions(options);};menu.Items.Insert(3,options);
 }
 // Fixed hit targets and a separate template: no glossy overlay or hover scaling on the button itself.
 static readonly ControlTemplate dockShape=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
 <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
 <Border Background='Transparent' AllowDrop='True'><ContentPresenter/></Border></ControlTemplate>");
 Button DockButton(string name,FrameworkElement content,Action action){
 var b=new AnimatedButton{AllowDrop=true,Template=dockShape,Width=Slot,Height=56,Cursor=System.Windows.Input.Cursors.Hand};
 b.Click+=delegate{action();};
 b.ToolTip=new ToolTip{Content=name,Placement=System.Windows.Controls.Primitives.PlacementMode.Top,VerticalOffset=-12,Background=Ink("#201F28"),Foreground=Ink("#D1CDE0"),BorderThickness=new Thickness(0),Padding=new Thickness(9,5,9,5)};
 ToolTipService.SetInitialShowDelay(b,350);
 System.Windows.Automation.AutomationProperties.SetName(b,name);
 var item=new DockItem();launchers.Add(item);
 var press=new ScaleTransform();
 b.PressChanged=delegate{
 var ease=Ease(b.IsPressed?.91:1,b.IsPressed?65:140);
 press.BeginAnimation(ScaleTransform.ScaleXProperty,ease);
 press.BeginAnimation(ScaleTransform.ScaleYProperty,ease);
 };
 var group=new TransformGroup();group.Children.Add(press);group.Children.Add(item.zoom);group.Children.Add(item.lift);group.Children.Add(item.shift);
 content.RenderTransformOrigin=new Point(.5,.5);content.RenderTransform=group;
 var face=new Grid{IsHitTestVisible=false};
 face.Children.Add(item.marker);face.Children.Add(content);b.Content=face;
 return b;
 }
 static readonly ControlTemplate dockMenuShape=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
 <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ContextMenu'>
 <Border Background='#FA191920' BorderBrush='#373547' BorderThickness='1' CornerRadius='13' Padding='5'><ItemsPresenter/></Border>
 </ControlTemplate>");
 static readonly ControlTemplate dockOptionShape=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
 <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='MenuItem'>
 <Border x:Name='option' Padding='10,7' Background='Transparent' CornerRadius='8'>
 <DockPanel><ContentPresenter ContentSource='Icon' Width='24'/><ContentPresenter ContentSource='Header' VerticalAlignment='Center'/></DockPanel>
 </Border>
 <ControlTemplate.Triggers>
 <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='option' Property='Background' Value='#36314E'/></Trigger>
 <Trigger Property='IsEnabled' Value='False'><Setter TargetName='option' Property='Opacity' Value='.42'/></Trigger>
 </ControlTemplate.Triggers></ControlTemplate>");
 void DockMenuStyle(ContextMenu actions){
 actions.Template=dockMenuShape;actions.HasDropShadow=false;
 string[] icons={"\uE8A7","\uE72B","\uE72A","\uE738","\uE710"};
 for(int i=0;i<actions.Items.Count;i++){
 var item=(MenuItem)actions.Items[i];
 item.Template=dockOptionShape;item.FontSize=13;item.Foreground=i==3?Ink("#FF9AA6"):Ink("#E5E3F1");
 var glyph=Label(icons[i],13,item.Foreground);glyph.FontFamily=new FontFamily("Segoe MDL2 Assets");
 item.Icon=glyph;
 if(i==0){var caption=Label((string)item.Header,13,item.Foreground,true);caption.MaxWidth=230;item.Header=caption;}
 }
 }
 static void AttachMenu(Button button,ContextMenu actions){
 button.ContextMenu=actions;
 actions.PlacementTarget=button;
 actions.Placement=System.Windows.Controls.Primitives.PlacementMode.Top;
 button.PreviewMouseRightButtonDown+=(o,e)=>{e.Handled=true;};
 button.PreviewMouseRightButtonUp+=(o,e)=>{e.Handled=true;actions.IsOpen=true;};
 }
 Grid DockVisual(){
 StopDockMotion();dragIndex=dragDestination=-1;pointerX=double.NaN;launchers.Clear();
 var box=new Grid{UseLayoutRounding=true,SnapsToDevicePixels=true};
 var row=new StackPanel{Orientation=Orientation.Horizontal,Background=Brushes.Transparent};
 foreach(string path in d.dockApps){
 string app=path;int i=launchers.Count;
 var button=DockButton(AppName(app),AppImage(app),delegate{Launch(app);});
 WireReorder(button,row,app,i);
 var actions=AnimatedMenu();

 actions.Items.Add(Command("Abrir "+AppName(app),delegate{Launch(app);}));
 actions.Items.Add(Command("Mover para a esquerda",delegate{MoveApp(app,-1);},i>0));
 actions.Items.Add(Command("Mover para a direita",delegate{MoveApp(app,1);},i<d.dockApps.Count-1));
 actions.Items.Add(Command("Remover do dock",delegate{d.dockApps.Remove(app);appImages.Remove(app);DockChanged();}));
 actions.Items.Add(Command("Adicionar aplicativos…",AddApp));
 DockMenuStyle(actions);AttachMenu(button,actions);row.Children.Add(button);
 }
 var plus=new Grid();
 plus.Children.Add(new Border{Width=14,Height=2,CornerRadius=new CornerRadius(1),Background=Ink("#B2A4FF")});
 plus.Children.Add(new Border{Width=2,Height=14,CornerRadius=new CornerRadius(1),Background=Ink("#B2A4FF")});
 var disk=Tile(plus,panelInk,11,0);disk.Width=disk.Height=32;
 var addApp=DockButton("Adicionar aplicativos",disk,AddApp);
 var choices=AnimatedMenu();DockOptions(choices);AttachMenu(addApp,choices);
 if(d.dockApps.Count>0)((Grid)addApp.Content).Children.Add(new Border{HorizontalAlignment=HorizontalAlignment.Left,Height=24,Width=1,Background=Ink("#393743")});
 row.Children.Add(addApp);
 var plate=new Border{Child=row,VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Center,CornerRadius=new CornerRadius(21),Padding=new Thickness(10,4,10,4),Background=surfaceInk,BorderBrush=edge,BorderThickness=new Thickness(0,1,0,0)};
 dockGlass=new Border{Width=row.Children.Count*Slot+20,Height=64,VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Center,CornerRadius=plate.CornerRadius,IsHitTestVisible=false};
 TintDock();
 box.Children.Add(dockGlass);box.Children.Add(plate);
 insertGuide=new Border{Width=3,Height=32,Background=laser,CornerRadius=new CornerRadius(2),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Bottom,Visibility=Visibility.Collapsed,IsHitTestVisible=false};
 box.Children.Add(insertGuide);plate.AllowDrop=true;WireDrop(box,row);
 row.MouseMove+=(o,e)=>AimDock(e.GetPosition(row).X);
 row.MouseLeave+=delegate{AimDock(-500);};
 return box;
 }
 void RefreshDock(){
 try{
 StopDockMotion();
 if(!d.dockEnabled){
 DisposeDock();
 launchers.Clear();appImages.Clear();return;
 }
 var area=DockScreen().WorkingArea;
 double logicalWidth=Slot*(d.dockApps.Count+1)+24;
 dockScale=Math.Min(dpi,(area.Width-20)/logicalWidth);
 int w=(int)Math.Ceiling(logicalWidth*dockScale),h=(int)Math.Ceiling(92*dockScale);
 var pt=new Pt{X=area.Left+(area.Width-w)/2,Y=area.Bottom-h-(int)Math.Round(10*dpi)};
 dockCrop=new Rect(pt.X+(w-(logicalWidth-4)*dockScale)/2,pt.Y+h-64*dockScale,(logicalWidth-4)*dockScale,64*dockScale);
 if(!ScreenToClient(host,ref pt))return;
 if(launcher==null){
 var setup=new HwndSourceParameters("Meu Dia Dock",w,h){ParentWindow=host,WindowStyle=0x42000000,UsesPerPixelTransparency=true};
 launcher=new HwndSource(setup);launcher.SizeToContent=SizeToContent.Manual;launcher.CompositionTarget.BackgroundColor=Colors.Transparent;
 }
 if(backdropBrush==null&&glass!=null)Frost();
 var rootDock=DockVisual();
 rootDock.LayoutTransform=new ScaleTransform(dockScale/dpi,dockScale/dpi);
 launcher.RootVisual=rootDock;
 if(!SetWindowPos(launcher.Handle,IntPtr.Zero,pt.X,pt.Y,w,h,0x50))throw new IOException();
 Log("Dock "+DockScreen().DeviceName+" "+w+"x"+h+" visivel="+IsWindowVisible(launcher.Handle));
 }catch(Exception ex){Log("Dock: "+ex.Message);status.Text="Não foi possível exibir o dock.";}
 }
 void Link(Environment.SpecialFolder folder,string name){
 string link=Path.Combine(Environment.GetFolderPath(folder),name+".lnk");
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 dynamic shortcut=shell.CreateShortcut(link);
 shortcut.TargetPath=current;shortcut.Arguments="";shortcut.WorkingDirectory=Path.GetDirectoryName(current);
 shortcut.WindowStyle=1;shortcut.Save();
 }
 void Startup(){
 try{Link(Environment.SpecialFolder.Startup,"Meu Dia Portatil");status.Foreground=green;status.Text="Início automático ativado.";}
 catch{status.Text="Não foi possível criar o atalho de início.";}
 }
 static void Snapshot(string path,string reason){
 string dir=Path.Combine(Path.GetDirectoryName(path),"backups");
 Directory.CreateDirectory(dir);
 string dest=Path.Combine(dir,"dia-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+reason+"-"+Guid.NewGuid().ToString("N")+".json");
 var raw=File.ReadAllText(path);
 var parsed=new JavaScriptSerializer().Deserialize<Data>(raw);
 if(parsed==null||parsed.jobs==null)throw new IOException("Dados inválidos para backup.");
 File.Copy(path,dest,false);
 if(File.ReadAllText(dest)!=raw)throw new IOException("Falha ao conferir o backup.");
 Log("Backup verificado: "+reason);
 }
 void RestartWith(string exe){
 if(moving!=null||inlineName!=null||themeWindow!=null||dimWindow!=null||resizing||dragIndex>=0||(insertGuide!=null&&insertGuide.IsVisible)||System.Windows.Input.Mouse.Captured!=null||busy||editor.Visibility==Visibility.Visible||name.Text.Length>0||price.Text.Length>0){MessageBox.Show("Termine ou limpe a nova tarefa antes de reiniciar.");return;}
 Save();if(status.Text!="")return;
 if(exe!=current){
 Snapshot(file,"antes-v"+ReleaseNumber);
 File.Copy(file,file+".antes-de-atualizar",true);
 }
 System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe,"--aguardar "+System.Diagnostics.Process.GetCurrentProcess().Id){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe)});
 Application.Current.Shutdown();
 }
 void UpdateLocal(){
 try{
 var picker=new Microsoft.Win32.OpenFileDialog{Title="Escolha a atualização do Meu Dia",Filter="Atualização do Meu Dia (*.cs)|*.cs",CheckFileExists=true};
 if(picker.ShowDialog()!=true)return;
 if(new FileInfo(picker.FileName).Length>2000000)throw new Exception("Arquivo muito grande.");
 string code=File.ReadAllText(picker.FileName);
 if(!code.Contains("// MeuDia-Update-v1")||!code.Contains("--aguardar"))throw new Exception("Arquivo incompatível com o Meu Dia.");
 if(MessageBox.Show("Este arquivo contém código executável sem assinatura. Continue somente se confiar na origem.\n"+picker.FileName+"\nAtualizar e reabrir?", "Meu Dia",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 InstallUpdate(code);
 }catch(Exception ex){Log(ex.ToString());MessageBox.Show(ex.Message,"Meu Dia");}
 }
 const int ReleaseNumber=35;
 DispatcherTimer updates=new DispatcherTimer();
 bool checking;
 static dynamic Github(string route){
 System.Net.ServicePointManager.SecurityProtocol=(System.Net.SecurityProtocolType)3072;
 var req=(System.Net.HttpWebRequest)System.Net.WebRequest.Create("https://api.github.com/repos/guilhermeaqw/MeuDia1"+route);
 req.UserAgent="MeuDia/"+ReleaseNumber;req.AllowAutoRedirect=false;req.Timeout=15000;req.ReadWriteTimeout=15000;
 using(var res=(System.Net.HttpWebResponse)req.GetResponse())
 using(var input=res.GetResponseStream())
 using(var output=new MemoryStream()){
 if((int)res.StatusCode!=200)throw new IOException("GitHub indisponível.");
 byte[] buf=new byte[8192];int n;
 while((n=input.Read(buf,0,buf.Length))>0){if(output.Length+n>1500000)throw new IOException("Resposta grande demais.");output.Write(buf,0,n);}
 return new JavaScriptSerializer().DeserializeObject(System.Text.Encoding.UTF8.GetString(output.ToArray()));
 }}
 static void VerifyPackage(string code){
 const string marker="// MeuDia-Signature: ";
 int split=code.LastIndexOf("\n"+marker,StringComparison.Ordinal);
 if(split<0)throw new IOException("Atualização sem assinatura.");
 byte[] signature=Convert.FromBase64String(code.Substring(split+1+marker.Length).Trim());
 byte[] bytes=System.Text.Encoding.UTF8.GetBytes(code.Substring(0,split+1));
 using(var key=new System.Security.Cryptography.RSACryptoServiceProvider(3072,new System.Security.Cryptography.CspParameters(24))){
 key.PersistKeyInCsp=false;
 key.FromXmlString("<RSAKeyValue><Modulus>2akORxcS9KzTWTqfGAkSrqtnqTjXzwa/9CXlNsE7W6o/wFU1G+Fb/JfvB5NgeUGhWjL13DXR19km+XlAz48uKg50566k8RocHhvt2vPlmy7GwTXuGokF0KykwRXvK80uD+fFvsBRfcbQ/TAFTm9ZmM8lrVfvPuPdoqyrRLEVoUDIsqIxukgjnxZzwkBE+NybnNn+CM2BKQdKjDYNnCdFB9zFn92YsibVJqmzSNITyKmG3duHPFPI9WPY6XoMEtU8/kdDduMIrT+ZIEtbvIvcO7c2UAn5NCn1dNh519ovEN2/qfwGZOBJuNuB+5U/BrhAV5LaWOfTqOmmLszuxEzL0k22wueKUk9qdho2mqqiUOyGtbn0VSuuLmoDRkAUz2I4nejjw4mDAOmaabhuuPCRFMypYlzpdMRPSYDnHOFcQ0mHEMoj4RfoEpOa91QaMA1Ghd+vxOwFwJYjJkUNxeMBf1SzRVbvxs1GwKhBtWhRsl4TlXmZoLEqUNkN7fJFLTmd</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>");
 if(!key.VerifyData(bytes,"SHA256",signature))throw new IOException("Assinatura inválida.");
 }
 }
 string verifiedHead;
 string FetchUpdate(bool manual){
 dynamic repo=Github("");
 if(Convert.ToInt64(repo["id"])!=1515157677L||Convert.ToInt64(repo["owner"]["id"])!=75343039L)throw new IOException("Conta inesperada.");
 object[] commits=(object[])Github("/commits?sha=main&path=MeuDia.cs&per_page=1");
 if(commits.Length==0)throw new IOException("Ainda não há publicação do MeuDia.cs.");
 dynamic head=commits[0];
 string sha=(string)head["sha"];
 if(!System.Text.RegularExpressions.Regex.IsMatch(sha,@"\A[a-f0-9]{40}\z"))throw new IOException("Referência inválida.");
 if(!manual&&verifiedHead==sha)return null;
 dynamic data=Github("/contents/MeuDia.cs?ref="+sha);
 if((string)data["type"]!="file"||(string)data["encoding"]!="base64")throw new IOException("Arquivo inválido.");
 string code=System.Text.Encoding.UTF8.GetString(Convert.FromBase64String((string)data["content"])).TrimStart((char)65279);
 VerifyPackage(code);
 var match=System.Text.RegularExpressions.Regex.Match(code,@"(?m)^[ \t]*const int ReleaseNumber=([0-9]+);");
 if(!match.Success||!code.Contains("// MeuDia-Update-v1")||!code.Contains("--aguardar"))throw new IOException("Formato incompatível.");
 int available=int.Parse(match.Groups[1].Value);
 Log("Assinatura válida. Instalada="+ReleaseNumber+" publicada="+available);
 if(available<=ReleaseNumber)verifiedHead=sha;
 return available>ReleaseNumber?code:null;
 }
 void CheckUpdates(bool manual){
 if(checking){if(manual)MessageBox.Show("Verificação em andamento.");return;}
 checking=true;
 var ui=Application.Current.Dispatcher;
 System.Threading.ThreadPool.QueueUserWorkItem(delegate(object ignored){
 string payload=null,error=null;
 try{payload=FetchUpdate(manual);}catch(Exception ex){error=ex.Message;Log(ex.ToString());}
 ui.BeginInvoke(new Action(delegate{
 try{
 if(!manual&&!updates.IsEnabled)return;
 if(error!=null||payload==null){if(manual)MessageBox.Show(error??"Você está na versão mais recente.","Meu Dia");return;}
 if(moving!=null||inlineName!=null||themeWindow!=null||dimWindow!=null||resizing||dragIndex>=0||(insertGuide!=null&&insertGuide.IsVisible)||System.Windows.Input.Mouse.Captured!=null||busy||editor.Visibility==Visibility.Visible||name.Text.Length>0||price.Text.Length>0||saveTimer.IsEnabled||notes.IsKeyboardFocusWithin||search.IsKeyboardFocusWithin){
 if(manual)MessageBox.Show("Feche os ajustes e conclua a edição para atualizar.");return;}
 InstallUpdate(payload);
 }catch(Exception ex){Log(ex.ToString());if(manual)MessageBox.Show(ex.Message);}
 finally{checking=false;}
 }));
 });
 }
 void InstallUpdate(string code){
 string dir=Path.Combine(Path.GetDirectoryName(file),"versoes",Guid.NewGuid().ToString("N"));
 Directory.CreateDirectory(dir);
 File.WriteAllText(Path.Combine(dir,"MeuDia.cs"),code);
 File.WriteAllText(Path.Combine(dir,"app.manifest"),@"<assembly xmlns=""urn:schemas-microsoft-com:asm.v1"" manifestVersion=""1.0""><compatibility xmlns=""urn:schemas-microsoft-com:compatibility.v1""><application><supportedOS Id=""{4a2f28e3-53b9-4441-ba9c-d69d4a4a6e38}""/><supportedOS Id=""{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}""/></application></compatibility></assembly>");
 string fw=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"Microsoft.NET","Framework","v4.0.30319");
 var info=new System.Diagnostics.ProcessStartInfo(Path.Combine(fw,"csc.exe"),"/win32manifest:app.manifest /nologo /target:winexe /optimize+ /codepage:65001 /lib:\"" + Path.Combine(fw,"WPF") + "\" /r:System.Windows.Forms.dll,System.Drawing.dll,Microsoft.CSharp.dll,PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Web.Extensions.dll /out:MeuDia.exe MeuDia.cs");
 info.WorkingDirectory=dir;info.UseShellExecute=false;info.CreateNoWindow=true;info.RedirectStandardOutput=true;
 using(var p=System.Diagnostics.Process.Start(info)){
 string output=p.StandardOutput.ReadToEnd();p.WaitForExit();
 if(p.ExitCode!=0){Log(output);throw new Exception("Falha na compilação. A versão atual permanece aberta. "+output);}
 }
 RestartWith(Path.Combine(dir,"MeuDia.exe"));
 }
 Dia(){
 for(int i=0;i<20 && host==IntPtr.Zero;i++){host=Desktop();if(host==IntPtr.Zero)System.Threading.Thread.Sleep(500);}
 if(host==IntPtr.Zero)throw new Exception("Área de trabalho indisponível. Tente novamente após o Windows iniciar.");
 Directory.CreateDirectory(Path.GetDirectoryName(file));
 if(File.Exists(file)){
 string raw=File.ReadAllText(file);
 d=json.Deserialize<Data>(raw);
 if(d==null||d.jobs==null)throw new IOException("Dados inválidos. Arquivo preservado.");
 try{
 string before=file+".antes-de-atualizar";
 if(File.Exists(before))Log("Cópia anterior presente. Conteúdo igual="+(File.ReadAllText(before)==raw));
 string marker=Path.Combine(Path.GetDirectoryName(file),"backup-v"+ReleaseNumber+".ok");
 if(!File.Exists(marker)){
 Snapshot(file,"inicio-v"+ReleaseNumber);
 File.WriteAllText(marker,"ok");
 }
 }catch(Exception err){Log("Erro de backup: "+err.GetType().Name);status.Text="Falha ao criar backup.";}
 }

 using(var g=System.Drawing.Graphics.FromHwnd(IntPtr.Zero))dpi=g.DpiX/96.0;
 InitialSize();

 Migrate();
 
 var card=new Border{VerticalAlignment=VerticalAlignment.Top,Child=new DockPanel(),CornerRadius=new CornerRadius(24),BorderThickness=new Thickness(1),BorderBrush=edge,Background=PanelTint()};Theme();
 System.Windows.Documents.TextElement.SetFontSize(card,14);System.Windows.Documents.TextElement.SetFontFamily(card,new FontFamily("Segoe UI"));
 var title=new DockPanel{Background=Brushes.Transparent,Cursor=System.Windows.Input.Cursors.SizeAll,Margin=new Thickness(3,0,0,0)};
 timeLabel.FontFamily=new FontFamily("Consolas");timeLabel.FontSize=22;timeLabel.FontWeight=FontWeights.SemiBold;timeLabel.Foreground=laser;
 timeLabel.VerticalAlignment=date.VerticalAlignment=VerticalAlignment.Center;
 title.Children.Add(timeLabel);title.Children.Add(date);
 Pt start=new Pt();int ox=0,oy=0;
  Action drag=delegate{Pt pt;if(!GetCursorPos(out pt))return;int nx=ox+pt.X-start.X,ny=oy+pt.Y-start.Y;var r=System.Windows.Forms.SystemInformation.VirtualScreen;nx=Math.Max(r.Left,Math.Min(nx,r.Right-100));ny=Math.Max(r.Top,Math.Min(ny,r.Bottom-42));if(nx!=x||ny!=y)Move(nx,ny);};
 title.MouseMove+=delegate{if(title.IsMouseCaptured)drag();};
 title.MouseLeftButtonDown+=delegate{if(title.IsMouseCaptured)return;GetCursorPos(out start);ox=x;oy=y;title.CaptureMouse();};
 title.LostMouseCapture+=delegate{Save();};

 title.MouseLeftButtonUp+=delegate{if(title.IsMouseCaptured){drag();var area=Screen.FromPoint(new System.Drawing.Point(x+20,y+12)).WorkingArea;int lx=Math.Max(area.Left,Math.Min(x,area.Right-width));int ly=Math.Max(area.Top,Math.Min(y,area.Bottom-height));if(lx!=x||ly!=y)Move(lx,ly);title.ReleaseMouseCapture();}};
 var menu=AnimatedMenu();
 var online=new MenuItem{Header="Verificar atualizações · v"+ReleaseNumber};online.Click+=delegate{CheckUpdates(true);};menu.Items.Add(online);
 var update=new MenuItem{Header="Instalar arquivo local…"};update.Click+=delegate{UpdateLocal();};menu.Items.Add(update);
 var restart=new MenuItem{Header="Reabrir"};restart.Click+=delegate{RestartWith(current);};menu.Items.Add(restart);
 var auto=new MenuItem{Header="Iniciar com o Windows"};auto.Click+=delegate{Startup();};menu.Items.Add(auto);
 var quit=new MenuItem{Header="Fechar Meu Dia"};quit.Click+=delegate{Save();if(status.Text=="")Application.Current.Shutdown();};menu.Items.Add(quit);
 var more=Icon("\uE713","Opções",delegate{menu.IsOpen=true;});menu.PlacementTarget=more;more.Height=32;more.ToolTip="Opções";
 more.Background=Brushes.Transparent;
 add=Btn("＋ Nova tarefa",delegate{Quick();},true);add.Background=purple;add.Padding=new Thickness(13,9,13,9);add.FontWeight=FontWeights.SemiBold;add.FontSize=13;
 var newGroup=new MenuItem{Header="Nova tarefa"};newGroup.Click+=delegate{Quick();};menu.Items.Insert(0,newGroup);CurrencyMenu(menu);BackgroundMenu(menu);RegisterDock(menu);DimMenu(menu);ShadowMenu(menu);var themes=new MenuItem{Header="Holograma e temas…"};themes.Click+=delegate{ShowThemes();};menu.Items.Insert(6,themes);
 date.Foreground=muted;date.FontSize=13;date.Margin=new Thickness(10,2,0,0);date.TextTrimming=TextTrimming.CharacterEllipsis;
 var heading=title;
  Orb(add);surface=card;card.LayoutTransform=zoomPanel;FitPanel();
 var split=(DockPanel)card.Child;DockPanel.SetDock(topbar,Dock.Top);split.Children.Add(topbar);
 var shell=new DockPanel{Margin=new Thickness(14,5,6,19)};split.Children.Add(shell);
 title.ToolTip="Arraste para mover o Meu Dia";
 SlimScroll(board);board.Content=root;root.Margin=new Thickness(0,0,4,0);var viewport=new Grid();viewport.Children.Add(board);viewport.Children.Add(dragLayer);shell.Children.Add(viewport);WireList();
 root.Children.Add(body);root.Children.Add(editor);root.Children.Add(status);
 status.FontSize=12;status.TextWrapping=TextWrapping.Wrap;
 var stats=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(12,6,0,6)};
 var dataPanel=new DockPanel();DockPanel.SetDock(projection,Dock.Right);dataPanel.Children.Add(projection);dataPanel.Children.Add(stats);
 readout.Child=dataPanel;readout.BorderBrush=edge;readout.BorderThickness=new Thickness(1,0,0,0);
 backdrop=Tile(readout,Brushes.Transparent,0,0);backdrop.Margin=new Thickness(2,4,4,9);body.Children.Add(backdrop);
 var labelSignal=Label("▰▰  PROGRESSO",11,beam,true);labelSignal.FontFamily=new FontFamily("Consolas");stats.Children.Add(labelSignal);
 percent.Foreground=laser;percent.FontSize=36;percent.FontFamily=new FontFamily("Consolas");percent.FontWeight=FontWeights.Bold;
 summary.Foreground=muted;summary.FontSize=12;summary.VerticalAlignment=VerticalAlignment.Center;summary.TextTrimming=TextTrimming.CharacterEllipsis;
 money.Foreground=beam;money.TextTrimming=TextTrimming.CharacterEllipsis;money.FontSize=12;
 var info=new DockPanel();DockPanel.SetDock(money,Dock.Right);info.Children.Add(money);info.Children.Add(summary);
 stats.Children.Add(percent);stats.Children.Add(info);progress.Margin=new Thickness(0,9,6,0);stats.Children.Add(progress);daily.Foreground=green;
 foreach(var t in new[]{name,price,notes,categoryName,search}){t.Padding=new Thickness(6);t.BorderThickness=new Thickness(0);t.Background=Brushes.Transparent;t.Foreground=green;t.CaretBrush=purple;t.FontSize=14;}
 name.MaxLength=180;categoryName.MaxLength=60;price.MaxLength=12;
 searchDelay.Tick+=delegate{Render();board.ScrollToTop();};
 search.TextChanged+=delegate{
 searchDelay.Stop();
 if(search.Text.Length==0){Render();board.ScrollToTop();}
 else searchDelay.Start();
 };
 var find=Icon("\uE721","Buscar",delegate{
 ToggleSearch(!searchOpen);
 });
 var findPanel=new DockPanel();var clear=Icon("\uE711","Fechar busca",delegate{ToggleSearch(false);});DockPanel.SetDock(clear,Dock.Right);findPanel.Children.Add(clear);findPanel.Children.Add(Label("  Buscar ",12,muted));findPanel.Children.Add(search);
 searchBox=Tile(findPanel,Ink("#24252A"),9,3);searchBox.Visibility=Visibility.Collapsed;searchBox.Margin=new Thickness(0,8,0,0);
 filters=Btn("＋ Grupo",delegate{Quick(null,"",null,true);});
 BuildTop(heading,find,more);
 tools.Children.Add(categoryBar);body.Children.Add(tools);body.Children.Add(searchBox);body.Children.Add(quickArea);
 list.Margin=new Thickness(0,9,0,0);body.Children.Add(list);
 foreach(var t in new[]{name,price,categoryName})t.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;Commit(o==categoryName);}else if(e.Key==System.Windows.Input.Key.Escape)CloseEditor();};
 notes.MinHeight=60;notes.AcceptsReturn=true;notes.TextWrapping=TextWrapping.Wrap;notes.VerticalScrollBarVisibility=ScrollBarVisibility.Disabled;notes.Text=d.notes;
 showNotes=!String.IsNullOrWhiteSpace(d.notes);


 var pad=new StackPanel();pad.Children.Add(Label("Notas",12,muted,true));pad.Children.Add(notes);
 notesArea.Margin=new Thickness(0,8,0,0);notesArea.Children.Add(Tile(pad,Ink("#8911151C"),12,9));notesArea.Visibility=showNotes?Visibility.Visible:Visibility.Collapsed;body.Children.Insert(body.Children.IndexOf(list),notesArea);ResizeBoard();
 saveTimer.Interval=TimeSpan.FromMilliseconds(450);saveTimer.Tick+=delegate{Save();};
 notes.TextChanged+=delegate{saveTimer.Stop();saveTimer.Start();};
 clock.Tick+=delegate{RefreshTime();};RefreshTime();

 Render();
 var parameters=new HwndSourceParameters("Meu Dia",width,height);
 parameters.ParentWindow=host;parameters.WindowStyle=0x42000000;
 parameters.UsesPerPixelTransparency=true;
 source=new HwndSource(parameters);
 source.CompositionTarget.BackgroundColor=Colors.Transparent;glass=new Border{Child=Frame(card),CornerRadius=new CornerRadius(24),VerticalAlignment=VerticalAlignment.Top};source.SizeToContent=SizeToContent.Manual;source.RootVisual=glass;
 source.Disposed+=delegate{Application.Current.Shutdown();};
 Application.Current.SessionEnding+=delegate{Save();};
 Locate(true);RefreshDock();ApplyShade();
 Application.Current.Exit+=delegate{DisposeDock();};
 var checkLayer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
 checkLayer.Tick+=delegate{MaintainDesktop();};checkLayer.Start();
 Application.Current.Exit+=delegate{checkLayer.Stop();ClearShadow();ClearShade();};
 // Wait for Windows to finish a wallpaper or display change before refreshing the cached image.
 var refresh=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};
 refresh.Tick+=delegate{
 if(resizing||title.IsMouseCaptured)return;
 refresh.Stop();Frost();
 };
 Action queueRefresh=delegate{refresh.Stop();refresh.Start();};
 Microsoft.Win32.UserPreferenceChangedEventHandler preference=(o,e)=>{
 if(e.Category==Microsoft.Win32.UserPreferenceCategory.Desktop||e.Category==Microsoft.Win32.UserPreferenceCategory.General)
 glass.Dispatcher.BeginInvoke(queueRefresh);
 };
 EventHandler display=(o,e)=>glass.Dispatcher.BeginInvoke(new Action(delegate{queueRefresh();RefreshDock();ApplyShade();if(dimWindow!=null)dimWindow.Content=DimPanel(dimWindow);}));
 Microsoft.Win32.SystemEvents.UserPreferenceChanged+=preference;
 Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=display;
 Application.Current.Exit+=delegate{
 refresh.Stop();
 Microsoft.Win32.SystemEvents.UserPreferenceChanged-=preference;
 Microsoft.Win32.SystemEvents.DisplaySettingsChanged-=display;
 };
 tray=new System.Windows.Forms.NotifyIcon{Icon=System.Drawing.SystemIcons.Application,Text="Meu Dia 35",Visible=true};
 var options=new System.Windows.Forms.ContextMenu();
 updates.Interval=TimeSpan.FromMinutes(5);
 updates.Tick+=delegate{CheckUpdates(false);};
 string disabled=Path.Combine(Path.GetDirectoryName(file),"github.disabled");
 var toggle=new System.Windows.Forms.MenuItem("Atualizações automáticas pelo GitHub");
 toggle.Checked=!File.Exists(disabled);
 if(toggle.Checked){updates.Start();CheckUpdates(false);}
 toggle.Click+=delegate{
 try{
 if(updates.IsEnabled){File.WriteAllText(disabled,"1");updates.Stop();}
 else{File.Delete(disabled);updates.Start();CheckUpdates(false);}
 toggle.Checked=updates.IsEnabled;
 }catch(Exception ex){MessageBox.Show(ex.Message);}
 };
 options.MenuItems.Add(toggle);
 options.MenuItems.Add("Escurecer área de trabalho…",delegate{ShowDimming();});
 options.MenuItems.Add("Verificar agora",delegate{CheckUpdates(true);});
 options.MenuItems.Add("Instalar arquivo local…",delegate{UpdateLocal();});
 options.MenuItems.Add("Reposicionar no monitor 2",delegate{Locate(false);});
 options.MenuItems.Add("Fechar Meu Dia",delegate{Save();if(status.Text=="")Application.Current.Shutdown();});
 tray.ContextMenu=options;
 tray.DoubleClick+=delegate{Locate(false);};
 Application.Current.Exit+=delegate{tray.Dispose();};
 try{Link(Environment.SpecialFolder.DesktopDirectory,"Meu Dia");}catch(Exception ex){Log(ex.Message);status.Text="Não foi possível criar o atalho na área de trabalho.";}
 try{Link(Environment.SpecialFolder.Startup,"Meu Dia Portatil");}catch(Exception ex){Log(ex.Message);status.Text="Falha ao configurar o início automático.";}
 
 }
 static Dia instance;
 [STAThread] static void Main(string[] args){
 int pid;
 if(args.Length==2 && args[0]=="--aguardar" && int.TryParse(args[1],out pid)){
 try{using(var old=System.Diagnostics.Process.GetProcessById(pid)){if(!old.WaitForExit(15000)){MessageBox.Show("O Meu Dia anterior continua aberto.");return;}}}catch(ArgumentException){}
 }
 bool first;using(var gate=new System.Threading.Mutex(true,"Local\\MeuDiaWidget",out first)){
 if(!first){MessageBox.Show("Já existe uma versão aberta. Feche MeuDia.exe no Gerenciador de Tarefas e tente novamente.");return;}
 try{
 var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
 app.DispatcherUnhandledException+=(o,e)=>{Log(e.Exception.ToString());MessageBox.Show(e.Exception.Message,"Meu Dia 35");e.Handled=true;app.Shutdown();};instance=new Dia();app.Run();
 }catch(Exception e){Log(e.ToString());MessageBox.Show(e.Message,"Meu Dia");}
 }}
}
// MeuDia-Signature: qy7h4VtUnm792m4hOHkDPjtbq6baL7ybo8wzlGsDNF7ls33Zs19ZwftAi7nsMWul8yhMyC0I5hLd6DJ3X64Pezn1YCXugsLjhi3jXP0CqVdDt7EX/Yj7pjgR4hwPOzdayJtMcznkdHxoR47vO6PH290DhD3JUIz964m8xaeXZ/UZjztbvrtN0UvxBN4cnybqZCl39wp58oZF6Vk60oLVLJNeHtZC3WSB+o2CcW5xkiQvUJbWuc2Qq9NgELKVhAU+wCv0eqYW5+cs5p3oB9BY/fUmyBCmEhzvi5cTAVpFnhO11d/uUMybdu62KDElJiOiOkx4cL+u8NHUX6RS3PhgkOwKHJKYtArumI5cAz6ZJkl+aJI8ZbAWm6WHOkDFp9wzsM7HUxcipa9g42+FDPicI5xVBPJhc/abo1/9wqmk+wFFvTb6K3lH/x6px4fWlqZFoLZqLu+/3Z+/BJkPRIzYNNXWt4GSYL2S13v7qPMF7PljSEE9nAOjyAg6h5G3gAzn
