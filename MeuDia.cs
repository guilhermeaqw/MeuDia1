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
 public string title,done="",client=""; public int stage;
 public bool daily;
 public decimal price;
}
public class Data {
 public List<string> clients=new List<string>();
 public List<Job> jobs=new List<Job>();
 public string notes="";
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
 TextBlock summary=new TextBlock(),date=new TextBlock(),status=new TextBlock{Foreground=Brushes.Firebrick};
 DispatcherTimer saveTimer=new DispatcherTimer(),clock=new DispatcherTimer();
 string day="";
 SolidColorBrush green=new SolidColorBrush(Color.FromRgb(17,33,55));
 Button Btn(string t,Action a,bool main=false){
 var b=new Button{Content=t,Padding=new Thickness(9,5,9,5),BorderThickness=new Thickness(0),Background=main?green:new SolidColorBrush(Color.FromArgb(90,255,255,255)),Foreground=main?Brushes.White:green,Cursor=System.Windows.Input.Cursors.Hand};
 var frame=new FrameworkElementFactory(typeof(Border));frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(16));frame.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));frame.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
 var presenter=new FrameworkElementFactory(typeof(ContentPresenter));presenter.SetValue(ContentPresenter.ContentProperty,new TemplateBindingExtension(ContentControl.ContentProperty));presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty,new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));presenter.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);frame.AppendChild(presenter);b.Template=new ControlTemplate(typeof(Button)){VisualTree=frame};
 b.Margin=new Thickness(2,0,0,0);b.MouseEnter+=delegate{b.Opacity=.72;};b.MouseLeave+=delegate{b.Opacity=1;};
 b.Click+=delegate{a();};return b;
 }
 DockPanel Row(Panel p,UIElement last,params UIElement[] right){
 var r=new DockPanel{Margin=new Thickness(0,4,0,4)};
 foreach(var el in right){DockPanel.SetDock(el,Dock.Right);r.Children.Add(el);}
 r.Children.Add(last);p.Children.Add(r);return r;
 }
 void Save(){
 saveTimer.Stop();
 try{
 d.notes=notes.Text;var mon=Screen.FromPoint(new System.Drawing.Point(x+width/2,y+height/2));d.screen=mon.DeviceName;d.x=x-mon.WorkingArea.Left;d.y=y-mon.WorkingArea.Top;
 File.WriteAllText(file+".tmp",json.Serialize(d));
 if(File.Exists(file))File.Replace(file+".tmp",file,file+".bak");else File.Move(file+".tmp",file);
 status.Text="";
 }catch(Exception){status.Foreground=Brushes.Firebrick;status.Text="Erro ao salvar. Verifique o espaço em disco.";}
 }
 static Brush Ink(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
 Brush purple=Ink("#5847DB"),muted=Ink("#58647E");
 string[] colors={"#6249CE","#007D79","#AD466B","#2D68BD","#AC5907"};
 string[] states={"A fazer","Em curso","Revisão","Concluída"};
 string[] fills={"#E8EDF5","#FFE8BE","#E5DFFF","#CCF3E5"};
 string[] inks={"#47556C","#864B00","#5633AD","#00624C"};
 TextBox clientName=new TextBox(),search=new TextBox();
 ComboBox client=new ComboBox();
 StackPanel tabs=new StackPanel{Orientation=Orientation.Horizontal};
 Grid progress=new Grid{Height=5,Margin=new Thickness(0,4,0,12)};
 ScrollViewer board=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
 Job editing;
 string renaming;
 int tab;
 double room;
 bool busy;
 TextBlock Label(string t,double size,Brush ink,bool bold=false){
 return new TextBlock{Text=t,FontSize=size,Foreground=ink,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};}
 Border Tile(UIElement el,Brush bg,double radius,double pad){
 return new Border{Child=el,Background=bg,CornerRadius=new CornerRadius(radius),Padding=new Thickness(pad)};}
 bool Done(Job j){return j.daily?j.done==day:!String.IsNullOrEmpty(j.done);}
 int Stage(Job j){return Done(j)?3:Math.Max(0,Math.Min(j.stage,2));}
 void CloseEditor(){
 foreach(FrameworkElement el in new FrameworkElement[]{name,price,daily,client,clientName}){var parent=el.Parent as Panel;if(parent!=null)parent.Children.Remove(el);}
 editor.Visibility=Visibility.Collapsed;editor.Children.Clear();editing=null;renaming=null;
 name.Clear();price.Clear();clientName.Clear();daily.IsChecked=false;status.Text="";board.MaxHeight=room;
 }
 void OpenEditor(Job job,string group,bool customer){
 if(editor.Visibility==Visibility.Visible){status.Text="Salve ou cancele a edição primeiro.";return;}
 editing=job;renaming=customer?group:null;
 editor.Visibility=Visibility.Visible;
 var form=new StackPanel();editor.Children.Add(Tile(form,Ink("#F0EEFF"),13,10));
 board.MaxHeight=Math.Max(70,room-(customer?93:173));
 var cancel=Btn("Cancelar",CloseEditor);
 var save=Btn("Salvar",delegate{Commit(customer);},true);save.Background=purple;
 Row(form,Label(customer?(group==null?"Novo cliente":"Editar cliente"):(job==null?"Nova tarefa":"Editar tarefa"),14,green,true),save,cancel);
 if(customer){
 clientName.Text=group??"";form.Children.Add(clientName);clientName.Focus();clientName.SelectAll();
 }else{
 name.Text=job==null?"":job.title;price.Text=job==null||job.price==0?"":job.price.ToString("0.00",br);
 daily.IsChecked=job!=null&&job.daily;
 client.Items.Clear();client.Items.Add("Sem cliente");foreach(string c in d.clients)client.Items.Add(c);
 client.SelectedIndex=d.clients.IndexOf(group??"")+1;
 form.Children.Add(name);client.Width=170;client.Height=29;
 Row(form,daily,price,Label("R$ ",12,muted),client);
 name.Focus();name.SelectAll();
 }
 }
 void Commit(bool customer){
 if(customer){
 string n=clientName.Text.Trim();
 if(n==""||String.Equals(n,"Sem cliente",StringComparison.OrdinalIgnoreCase)){status.Text="Informe o nome do cliente.";return;}
 foreach(string c in d.clients)if(c!=renaming&&String.Equals(n,c,StringComparison.OrdinalIgnoreCase)){status.Text="Esse cliente já existe.";return;}
 if(renaming==null)d.clients.Add(n);
 else{d.clients[d.clients.IndexOf(renaming)]=n;foreach(Job j in d.jobs)if(j.client==renaming)j.client=n;}
 }else{
 decimal v=0;string s=price.Text.Trim();
 if(name.Text.Trim()==""){status.Text="Digite o nome da tarefa.";return;}
 if(s!=""&&(!decimal.TryParse(s.Replace('.',','),NumberStyles.AllowDecimalPoint,br,out v)||v>999999999||decimal.Round(v,2)!=v)){status.Text="Use um valor como 80,50.";return;}
 var j=editing??new Job();bool ok=Done(j);j.title=name.Text.Trim();j.price=v;j.daily=daily.IsChecked==true;
 j.client=client.SelectedIndex>0?(string)client.SelectedItem:"";
 if(!ok)j.done="";else if(j.daily)j.done=day;
 if(editing==null)d.jobs.Add(j);
 }
 CloseEditor();tab=0;search.Clear();Save();Render();
 }
 void Item(Panel p,Job j){
 int stage=Stage(j);
 var line=new StackPanel();
 var title=Label(j.title,13,stage==3?muted:green,true);title.ToolTip=j.title;
 if(stage==3)title.TextDecorations=TextDecorations.Strikethrough;
 line.Children.Add(title);
 string detail=(j.daily?"Diária   ":"")+(j.price>0?j.price.ToString("C",br):"");
 if(detail!="")line.Children.Add(Label(detail,11,muted));
 var edit=Btn("",delegate{OpenEditor(j,j.client,false);});edit.Content=line;edit.HorizontalContentAlignment=HorizontalAlignment.Stretch;edit.Background=Brushes.Transparent;edit.Padding=new Thickness(3);edit.ToolTip="Editar tarefa ou trocar cliente";
 var choice=new ContextMenu();
 for(int i=0;i<4;i++){int k=i;var entry=new MenuItem{Header=states[k],IsChecked=stage==k};
 entry.Click+=delegate{j.stage=k==3?0:k;j.done=k==3?day:"";Save();Render();};choice.Items.Add(entry);}
 var pill=Btn(states[stage],delegate{choice.IsOpen=true;});pill.Width=94;pill.Height=28;pill.FontSize=12;choice.PlacementTarget=pill;
 pill.Foreground=Ink(inks[stage]);pill.Background=Ink(fills[stage]);pill.ToolTip="Mudar status";
 var del=Btn("×",delegate{if(editing==j){status.Text="Cancele a edição primeiro.";return;}
 busy=true;try{if(MessageBox.Show("Excluir "+j.title+"?","Meu Dia",MessageBoxButton.YesNo)==MessageBoxResult.Yes){d.jobs.Remove(j);Save();Render();}}finally{busy=false;}});
 del.ToolTip="Excluir tarefa";del.Foreground=muted;del.Background=Brushes.Transparent;
 var row=Row(p,edit,del,pill);row.Margin=new Thickness(0,3,0,3);
 }
 void Render(){
 day=DateTime.Today.ToString("yyyyMMdd");date.Text=DateTime.Today.ToString("ddd, d MMM",br);
 list.Children.Clear();tabs.Children.Clear();progress.Children.Clear();progress.ColumnDefinitions.Clear();
 int[] counts=new int[4];decimal total=0;
 foreach(Job j in d.jobs){counts[Stage(j)]++;if(j.done==day)total+=j.price;}
 summary.Text=(d.jobs.Count-counts[3])+" pendentes   ·   "+counts[3]+" concluídas"+(total>0?"   ·   "+total.ToString("C",br)+" hoje":"");
 string[] bar={"#BDC8DC","#F5AD3D","#8665E3","#12AC85"};
 for(int i=0;i<4;i++){
 int count=d.jobs.Count==0&&i==0?1:counts[i];if(count==0)continue;
 int col=progress.ColumnDefinitions.Count;progress.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(count,GridUnitType.Star)});
 var b=new Border{CornerRadius=new CornerRadius(2),Background=Ink(bar[i]),Margin=new Thickness(0,0,2,0),ToolTip=states[i]+" · "+counts[i]};Grid.SetColumn(b,col);progress.Children.Add(b);}
 string[] labels={"Todas","Pendentes","Concluídas"};
 for(int i=0;i<3;i++){int k=i;var t=Btn(labels[i],delegate{tab=k;Render();board.ScrollToTop();});t.FontSize=12;t.Background=tab==k?Ink("#E7E3FF"):Brushes.Transparent;t.Foreground=tab==k?purple:muted;tabs.Children.Add(t);}
 var groups=new List<string>(d.clients);groups.Add("");
 string q=search.Text.Trim();int index=0;
 foreach(string group in groups){
 Brush color=group==""?muted:Ink(colors[index++%colors.Length]);
 var jobs=d.jobs.FindAll(j=>(j.client??"")==group&&(tab==0||(tab==2)==Done(j))&&(group.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0||j.title.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0));
 if(jobs.Count==0&&(group==""||tab!=0||group.IndexOf(q,StringComparison.OrdinalIgnoreCase)<0))continue;
 var panel=new StackPanel();var tile=Tile(panel,Ink("#F7FFFFFF"),14,10);tile.Margin=new Thickness(0,0,4,9);list.Children.Add(tile);
 string label=group==""?"Sem cliente":group;
 var head=Label(label+"   ·   "+jobs.Count,14,color,true);head.ToolTip=label;
 var plus=Btn("＋ Tarefa",delegate{OpenEditor(null,group,false);});plus.FontSize=12;plus.Foreground=color;plus.Background=Brushes.Transparent;
 var rename=Btn("Editar",delegate{OpenEditor(null,group,true);});rename.FontSize=11;rename.Foreground=muted;if(group=="")rename.Visibility=Visibility.Collapsed;
 var header=Row(panel,head,plus,rename);header.Margin=new Thickness(0,0,0,4);
 panel.Children.Add(new Border{Height=1,Background=Ink("#E6EAF2")});
 foreach(Job j in jobs)Item(panel,j);
 if(jobs.Count==0)panel.Children.Add(Label("Nenhuma tarefa ainda",12,muted));
 }
 if(list.Children.Count==0){var empty=Label(d.clients.Count+d.jobs.Count==0?"Adicione um cliente ou crie sua primeira tarefa.":"Nenhuma tarefa neste filtro.",13,muted);empty.Margin=new Thickness(6,18,0,18);list.Children.Add(empty);}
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
 static void Log(string msg){try{File.AppendAllText(Path.Combine(Path.GetTempPath(),"MeuDia14.log"),msg+Environment.NewLine);}catch{}}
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
 BitmapImage wall;
 string cached;
 void Frost(){
 try{
 var bounds=Screen.FromPoint(new System.Drawing.Point(x+width/2,y+height/2)).Bounds;
 string path=null;int mode=4;uint bg=0;
 var api=(Wallpaper)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD")));
 try{
 uint count;api.GetMonitorDevicePathCount(out count);
 api.GetPosition(out mode);api.GetBackgroundColor(out bg);
 for(uint i=0;i<count;i++){string id;RectI r;api.GetMonitorDevicePathAt(i,out id);api.GetMonitorRECT(id,out r);
 if(r.L==bounds.Left && r.T==bounds.Top){api.GetWallpaper(id,out path);break;}}
 if(String.IsNullOrEmpty(path))api.GetWallpaper(null,out path);
 }finally{Marshal.ReleaseComObject(api);}
 if(!File.Exists(path))throw new IOException();
 string key=path+File.GetLastWriteTimeUtc(path).Ticks;
 if(cached!=key){
 var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.CreateOptions=BitmapCreateOptions.IgnoreImageCache;img.UriSource=new Uri(path,UriKind.Absolute);img.EndInit();img.Freeze();wall=img;cached=key;}
 if(mode==5)bounds=System.Windows.Forms.SystemInformation.VirtualScreen;
 double w=wall.PixelWidth,h=wall.PixelHeight;
 if(mode==2){w=bounds.Width;h=bounds.Height;}
 if(mode>=3){double f=mode==3?Math.Min(bounds.Width/w,bounds.Height/h):Math.Max(bounds.Width/w,bounds.Height/h);w*=f;h*=f;}
 double l=bounds.Left+(bounds.Width-w)/2-x,t=bounds.Top+(bounds.Height-h)/2-y;
 var v=new DrawingVisual();
 using(var dc=v.RenderOpen()){
 dc.DrawRectangle(new SolidColorBrush(Color.FromRgb((byte)bg,(byte)(bg>>8),(byte)(bg>>16))),null,new Rect(0,0,width,height));
 if(mode==1){
 var tile=new ImageBrush(wall){TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(bounds.Left-x,bounds.Top-y,w,h)};
 dc.DrawRectangle(tile,null,new Rect(0,0,width,height));
 }else dc.DrawImage(wall,new Rect(l,t,w,h));
 }
 var small=new RenderTargetBitmap((width+3)/4,(height+3)/4,24,24,PixelFormats.Pbgra32);small.Render(v);small.Freeze();
 var layer=new System.Windows.Controls.Image{Source=small,Stretch=Stretch.Fill,Effect=new System.Windows.Media.Effects.BlurEffect{Radius=5}};
 var size=new Size(small.PixelWidth,small.PixelHeight);layer.Measure(size);layer.Arrange(new Rect(new Point(0,0),size));layer.UpdateLayout();
 var result=new RenderTargetBitmap(small.PixelWidth,small.PixelHeight,96,96,PixelFormats.Pbgra32);result.Render(layer);result.Freeze();
 glass.Background=new ImageBrush(result){Stretch=Stretch.Fill,AlignmentY=AlignmentY.Top,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,470,height*470.0/width)};
 }catch(Exception ex){glass.Background=new SolidColorBrush(Color.FromArgb(175,196,215,240));Log("Fundo translúcido: "+ex.GetType().Name);}
 }
 void Locate(bool restore){
 var m=Target();var r=m.WorkingArea;
 bool saved=restore && d.screen==m.DeviceName;
 int left=r.Left+(saved?(int)d.x:28),top=r.Top+(saved?(int)d.y:28);
 Move(Math.Max(r.Left,Math.Min(left,r.Right-width)),Math.Max(r.Top,Math.Min(top,r.Bottom-height)));
 Frost(); Log("Monitor "+m.DeviceName+" area "+r+" painel "+x+","+y+" visivel="+IsWindowVisible(source.Handle));
 if(!IsWindowVisible(source.Handle))throw new Exception("O Windows ocultou o painel. Verifique se os ícones da área de trabalho estão visíveis.");
 }
 void Move(int left,int top){
 var p=new Pt{X=left,Y=top};RectI r;
 if(!ScreenToClient(host,ref p)||!GetClientRect(host,out r))throw new Exception("Área de trabalho indisponível.");
 if(p.X+width<=0||p.Y+height<=0||p.X>=r.R||p.Y>=r.B)throw new Exception("Monitor fora da área do Explorer.");
 x=left;y=top;
 if(!SetWindowPos(source.Handle,IntPtr.Zero,p.X,p.Y,width,height,0x50))throw new Exception("Falha ao posicionar o painel.");
 }
 System.Windows.Forms.NotifyIcon tray;
 static string current=System.Reflection.Assembly.GetExecutingAssembly().Location;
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
 if(busy||editor.Visibility==Visibility.Visible||name.Text.Length>0||price.Text.Length>0){MessageBox.Show("Termine ou limpe a nova tarefa antes de reiniciar.");return;}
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
 const int ReleaseNumber=14;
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
 static string FetchUpdate(){
 dynamic repo=Github("");
 if(Convert.ToInt64(repo["id"])!=1515157677L||Convert.ToInt64(repo["owner"]["id"])!=75343039L)throw new IOException("Conta inesperada.");
 object[] commits=(object[])Github("/commits?sha=main&path=MeuDia.cs&per_page=1");
 if(commits.Length==0)throw new IOException("Ainda não há publicação do MeuDia.cs.");
 dynamic head=commits[0];
 string sha=(string)head["sha"];
 if(!System.Text.RegularExpressions.Regex.IsMatch(sha,@"\A[a-f0-9]{40}\z"))throw new IOException("Referência inválida.");
 dynamic data=Github("/contents/MeuDia.cs?ref="+sha);
 if((string)data["type"]!="file"||(string)data["encoding"]!="base64")throw new IOException("Arquivo inválido.");
 string code=System.Text.Encoding.UTF8.GetString(Convert.FromBase64String((string)data["content"])).TrimStart((char)65279);
 VerifyPackage(code);
 var match=System.Text.RegularExpressions.Regex.Match(code,@"(?m)^[ \t]*const int ReleaseNumber=([0-9]+);");
 if(!match.Success||!code.Contains("// MeuDia-Update-v1")||!code.Contains("--aguardar"))throw new IOException("Formato incompatível.");
 int available=int.Parse(match.Groups[1].Value);
 Log("Assinatura válida. Instalada="+ReleaseNumber+" publicada="+available);
 return available>ReleaseNumber?code:null;
 }
 void CheckUpdates(bool manual){
 if(checking){if(manual)MessageBox.Show("Verificação em andamento.");return;}
 checking=true;
 var ui=Application.Current.Dispatcher;
 System.Threading.ThreadPool.QueueUserWorkItem(delegate(object ignored){
 string payload=null,error=null;
 try{payload=FetchUpdate();}catch(Exception ex){error=ex.Message;Log(ex.ToString());}
 ui.BeginInvoke(new Action(delegate{
 try{
 if(!manual&&!updates.IsEnabled)return;
 if(error!=null||payload==null){if(manual)MessageBox.Show(error??"Você está na versão mais recente.","Meu Dia");return;}
 if(busy||editor.Visibility==Visibility.Visible||name.Text.Length>0||price.Text.Length>0||saveTimer.IsEnabled||notes.IsKeyboardFocusWithin||search.IsKeyboardFocusWithin){
 if(manual)MessageBox.Show("Conclua a edição e clique fora das notas para atualizar.");return;}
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
 double scale;
 using(var g=System.Drawing.Graphics.FromHwnd(IntPtr.Zero))scale=g.DpiX/96.0;
 width=(int)Math.Ceiling(470*scale);height=Math.Min(Target().WorkingArea.Height-14,(int)Math.Ceiling(600*scale));
 room=Math.Max(125,height/scale-252);
 if(d.clients==null)d.clients=new List<string>();
 
 var card=new Border{VerticalAlignment=VerticalAlignment.Top,Child=new ScrollViewer{Content=root,MaxHeight=height/scale-39,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},CornerRadius=new CornerRadius(23),BorderThickness=new Thickness(1.5),BorderBrush=Brushes.White,Padding=new Thickness(20,16,20,18),Background=new LinearGradientBrush(Color.FromArgb(242,248,250,255),Color.FromArgb(229,226,232,250),55)};
 System.Windows.Documents.TextElement.SetFontSize(card,14);System.Windows.Documents.TextElement.SetFontFamily(card,new FontFamily("Segoe UI"));
 var title=new TextBlock{Text="Meu Dia",FontSize=24,FontWeight=FontWeights.SemiBold,Foreground=green,Cursor=System.Windows.Input.Cursors.SizeAll};
 Pt start=new Pt();int ox=0,oy=0;
 title.MouseLeftButtonDown+=delegate{GetCursorPos(out start);ox=x;oy=y;title.CaptureMouse();};
 title.MouseMove+=delegate{if(title.IsMouseCaptured){Pt pt;GetCursorPos(out pt);Move(ox+pt.X-start.X,oy+pt.Y-start.Y);}};
 title.MouseLeftButtonUp+=delegate{title.ReleaseMouseCapture();Frost();Save();};
 var menu=new ContextMenu();
 var online=new MenuItem{Header="Verificar atualizações · v"+ReleaseNumber};online.Click+=delegate{CheckUpdates(true);};menu.Items.Add(online);
 var update=new MenuItem{Header="Instalar arquivo local…"};update.Click+=delegate{UpdateLocal();};menu.Items.Add(update);
 var restart=new MenuItem{Header="Reabrir"};restart.Click+=delegate{RestartWith(current);};menu.Items.Add(restart);
 var auto=new MenuItem{Header="Iniciar com o Windows"};auto.Click+=delegate{Startup();};menu.Items.Add(auto);
 var quit=new MenuItem{Header="Fechar Meu Dia"};quit.Click+=delegate{Save();if(status.Text=="")Application.Current.Shutdown();};menu.Items.Add(quit);
 var more=Btn("•••",delegate{menu.IsOpen=true;});menu.PlacementTarget=more;more.Height=32;more.ToolTip="Opções";
 var add=Btn("＋ Tarefa",delegate{OpenEditor(null,"",false);},true);add.Background=purple;
 var addClient=Btn("＋ Cliente",delegate{OpenEditor(null,null,true);});addClient.Foreground=purple;
 date.Foreground=muted;date.FontSize=12;date.VerticalAlignment=VerticalAlignment.Center;date.Margin=new Thickness(0,0,8,0);
 Row(root,title,more,add,addClient,date);
 root.Children.Add(body);status.FontSize=12;status.TextWrapping=TextWrapping.Wrap;body.Children.Add(status);
 summary.Foreground=muted;summary.FontSize=13;summary.Margin=new Thickness(0,3,0,4);body.Children.Add(summary);body.Children.Add(progress);
 foreach(var t in new[]{name,price,notes,clientName,search}){t.Padding=new Thickness(6);t.BorderThickness=new Thickness(0);t.Background=Brushes.White;t.Foreground=green;t.FontSize=13;}
 name.MaxLength=180;clientName.MaxLength=60;price.MaxLength=12;price.Width=68;name.ToolTip="Nome da tarefa";price.ToolTip="Valor";client.ToolTip="Cliente";
 search.Width=105;search.ToolTip="Buscar tarefa ou cliente";search.TextChanged+=delegate{Render();board.ScrollToTop();};
 var find=new StackPanel{Orientation=Orientation.Horizontal};find.Children.Add(Label("Buscar ",11,muted));find.Children.Add(search);
 Row(body,tabs,find);body.Children.Add(editor);board.MaxHeight=room;board.Content=list;board.Margin=new Thickness(0,6,0,0);body.Children.Add(board);
 foreach(var t in new[]{name,price,clientName})t.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;Commit(o==clientName);}else if(e.Key==System.Windows.Input.Key.Escape)CloseEditor();};
 body.Children.Add(Label("Notas",13,green,true));
 notes.Height=51;notes.AcceptsReturn=true;notes.TextWrapping=TextWrapping.Wrap;notes.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;notes.Text=d.notes;notes.Background=Brushes.Transparent;
 var paper=Tile(notes,Ink("#CEFFFFFF"),12,2);paper.Margin=new Thickness(0,4,0,0);body.Children.Add(paper);
 saveTimer.Interval=TimeSpan.FromMilliseconds(450);saveTimer.Tick+=delegate{Save();};
 notes.TextChanged+=delegate{saveTimer.Stop();saveTimer.Start();};
 clock.Interval=TimeSpan.FromMinutes(1);clock.Tick+=delegate{if(day!=DateTime.Today.ToString("yyyyMMdd"))Render();};clock.Start();

 Render();
 var parameters=new HwndSourceParameters("Meu Dia",width,height);
 parameters.ParentWindow=host;parameters.WindowStyle=0x42000000;
 parameters.UsesPerPixelTransparency=true;
 source=new HwndSource(parameters);
 source.CompositionTarget.BackgroundColor=Colors.Transparent;glass=new Border{Child=card,CornerRadius=new CornerRadius(23),VerticalAlignment=VerticalAlignment.Top};source.RootVisual=glass;
 source.Disposed+=delegate{Application.Current.Shutdown();};
 Application.Current.SessionEnding+=delegate{Save();};
 Locate(true);
 tray=new System.Windows.Forms.NotifyIcon{Icon=System.Drawing.SystemIcons.Application,Text="Meu Dia 14",Visible=true};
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
 app.DispatcherUnhandledException+=(o,e)=>{Log(e.Exception.ToString());MessageBox.Show(e.Exception.Message,"Meu Dia 14");e.Handled=true;app.Shutdown();};instance=new Dia();app.Run();
 }catch(Exception e){Log(e.ToString());MessageBox.Show(e.Message,"Meu Dia");}
 }}
}
// MeuDia-Signature: LITht9jP11zPEixB+FkqQZiXdanc222w+sFo1CTaKRdgd7pfRkhi/3ETO2W4PdLXbdGJn+gZskgpXaDeREi/gYUR2hLmRPEceYChL5lfS2JzyHwex4auCoNy3BYWvemgWWb/lklHLIvifWMqjS/iyyTUBz+QAn7wMLV1lQTbK9YHVo2ta9d2qgkL+rsEQvhrNrmHctNkQDk1+PUTq6wv9Lcu69ec3OXdTW8N0KJp+MtICKo5/HGTFRq24qak36AUPfpNaWu0qylNkEUq48dr+ceFsuOzdflyNUy6XHKTSIQ0LMzZso3NTqIPAn8fWcC9XNU5+k7txep3JdzU+stJiIQkEBpJoNKJpWuwQraw2XwaWqezYVRoQg81QKUzT+nHkCQJpUlgfP6vvMhzD4/L8qGWBoKTRNGCyYIvs3i94XKBAdx9YY41hKZnuWaGwJyVL8Q0AjFMvmgKkWgUKG0uASDyVlQn1ADofmajJykIXVTp7jq6lAS7zxwuH1pEKwsK
