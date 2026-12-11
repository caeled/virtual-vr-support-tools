using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace PrivateWiFiLens {
 public class Radio {
  public string SSID, BSSID, Band; public int RSSI, Quality, Channel, MHz; public bool Current;
 }
 public class Adapter {
  public Guid Id; public string Name; public override string ToString() { return Name; }
 }
 public class Sample {
  public List<Radio> Radios = new List<Radio>(); public string Message=""; public int? ConnectedQuality;
 }
 public static class Native {
  [DllImport("wlanapi.dll")] static extern uint WlanOpenHandle(uint version, IntPtr reserved, out uint negotiated, out IntPtr handle);
  [DllImport("wlanapi.dll")] static extern uint WlanCloseHandle(IntPtr handle, IntPtr reserved);
  [DllImport("wlanapi.dll")] static extern uint WlanEnumInterfaces(IntPtr handle, IntPtr reserved, out IntPtr list);
  [DllImport("wlanapi.dll")] static extern uint WlanGetNetworkBssList(IntPtr handle, ref Guid id, IntPtr ssid, uint type, [MarshalAs(UnmanagedType.Bool)] bool security, IntPtr reserved, out IntPtr list);
  [DllImport("wlanapi.dll")] static extern uint WlanQueryInterface(IntPtr handle, ref Guid id, uint opcode, IntPtr reserved, out uint size, out IntPtr data, out uint type);
  [DllImport("wlanapi.dll")] static extern uint WlanScan(IntPtr handle, ref Guid id, IntPtr ssid, IntPtr ies, IntPtr reserved);
  [DllImport("wlanapi.dll")] static extern void WlanFreeMemory(IntPtr ptr);
  // Explicit Windows SDK ABI offsets avoid locale-dependent parsing of netsh text.
  public const int InterfaceSize=532, BssSize=360, ConnectionSize=604;
  static IntPtr Open() { uint version; IntPtr h; Check(WlanOpenHandle(2,IntPtr.Zero,out version,out h)); return h; }
  static void Check(uint code) { if(code!=0) throw new Win32Exception((int)code); }
  public static string Error(Exception e) {
   Win32Exception w=e as Win32Exception;
   if(w!=null && w.NativeErrorCode==5) return "Windows denied Wi-Fi access. Recent Windows versions may require Location access for desktop apps. Choose whether to allow it in Settings; this app changes no permissions. Work policies may prevent access.";
   if(w!=null && w.NativeErrorCode==1062) return "Windows WLAN AutoConfig service is not running. No settings were changed.";
   return e.Message;
  }
  public static List<Adapter> Adapters() {
   IntPtr h=Open(),p=IntPtr.Zero; try {
    Check(WlanEnumInterfaces(h,IntPtr.Zero,out p)); int count=Marshal.ReadInt32(p,0);
    if(count<0||count>64)throw new InvalidDataException("Invalid adapter list.");
    var list=new List<Adapter>(); for(int i=0;i<count;i++) {
     IntPtr entry=IntPtr.Add(p,8+i*InterfaceSize); byte[] guid=new byte[16];Marshal.Copy(entry,guid,0,16);
     list.Add(new Adapter{Id=new Guid(guid),Name=Marshal.PtrToStringUni(IntPtr.Add(entry,16),256).TrimEnd('\0')});
    } return list;
   } finally {if(p!=IntPtr.Zero)WlanFreeMemory(p);WlanCloseHandle(h,IntPtr.Zero);}
  }
  static string Mac(IntPtr ptr,int offset) {byte[] b=new byte[6];Marshal.Copy(IntPtr.Add(ptr,offset),b,0,6);return string.Join(":",b.Select(x=>x.ToString("X2")).ToArray());}
  static string Name(IntPtr ptr,int offset) {
   int len=Marshal.ReadInt32(ptr,offset);if(len<0||len>32)throw new InvalidDataException("Invalid SSID length.");
   if(len==0)return "(hidden / empty SSID)";byte[] b=new byte[len];Marshal.Copy(IntPtr.Add(ptr,offset+4),b,0,len);
   return new string(Encoding.UTF8.GetString(b).Select(c=>char.IsControl(c)?'\uFFFD':c).ToArray());
  }
  public static int Channel(int mhz) {
   if(mhz==2484)return 14;
   if(mhz>=2412&&mhz<=2472&&(mhz-2407)%5==0)return (mhz-2407)/5;
   if(mhz==5935)return 2;
   if(mhz>=5955&&mhz<=7115&&(mhz-5950)%5==0)return (mhz-5950)/5;
   if(mhz>=4910&&mhz<=4980&&(mhz-4000)%5==0)return (mhz-4000)/5;
   if(mhz>=5000&&mhz<5925&&(mhz-5000)%5==0)return (mhz-5000)/5;
   return 0;
  }
  public static string Band(int mhz) {return mhz>=2400&&mhz<2500?"2.4 GHz":mhz>=4900&&mhz<5925?"5 GHz":mhz>=5925&&mhz<=7125?"6 GHz":"Other";}
  public static Radio ParseBss(IntPtr entry) {
   int khz=Marshal.ReadInt32(entry,92),q=Marshal.ReadInt32(entry,60),r=Marshal.ReadInt32(entry,56);
   int mhz=khz/1000;
   return new Radio{SSID=Name(entry,0),BSSID=Mac(entry,40),RSSI=r,Quality=Math.Max(0,Math.Min(100,q)),MHz=mhz,Channel=Channel(mhz),Band=Band(mhz)};
  }
  public static Sample Read(Guid id) {
   IntPtr h=Open(),p=IntPtr.Zero,c=IntPtr.Zero;var result=new Sample();string connectedMac=null;
   try {
    uint size,type;uint code=WlanQueryInterface(h,ref id,7,IntPtr.Zero,out size,out c,out type);
    if(code==0 && size>=ConnectionSize && Marshal.ReadInt32(c,0)==1) {connectedMac=Mac(c,560);result.ConnectedQuality=Math.Max(0,Math.Min(100,Marshal.ReadInt32(c,576)));}
    else if(code==5) result.Message="Current connection access was denied; cached nearby entries may still be available.";
    Check(WlanGetNetworkBssList(h,ref id,IntPtr.Zero,3,false,IntPtr.Zero,out p));
    int total=Marshal.ReadInt32(p,0),count=Marshal.ReadInt32(p,4);
    if(total<8||count<0||count>4096||8L+(long)count*BssSize>total)throw new InvalidDataException("Invalid Windows BSS list size.");
    for(int i=0;i<count;i++) {Radio row=ParseBss(IntPtr.Add(p,8+i*BssSize));row.Current=row.BSSID==connectedMac;result.Radios.Add(row);}
    result.Radios=result.Radios.GroupBy(x=>x.BSSID+"/"+x.MHz).Select(g=>g.First()).OrderByDescending(x=>x.Current).ThenByDescending(x=>x.RSSI).ToList();
    return result;
   } finally {if(p!=IntPtr.Zero)WlanFreeMemory(p);if(c!=IntPtr.Zero)WlanFreeMemory(c);WlanCloseHandle(h,IntPtr.Zero);}
  }
  public static void Scan(Guid id) {IntPtr h=Open();try{Check(WlanScan(h,ref id,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero));}finally{WlanCloseHandle(h,IntPtr.Zero);}}
 }
 public class Plot : Panel {
  public List<Radio> Radios=new List<Radio>(); public List<int?> History=new List<int?>(); public bool Trend;
  public Plot() {DoubleBuffered=true;BackColor=Color.FromArgb(18,37,51);}
  public static Color Strength(int dbm) {return dbm>=-60?Color.FromArgb(93,211,174):dbm>=-75?Color.FromArgb(241,193,105):Color.FromArgb(219,130,112);}
  protected override void OnPaint(PaintEventArgs e) {base.OnPaint(e);Render(e.Graphics,ClientRectangle,Radios,History,Trend);}
  public static void Render(Graphics g,Rectangle bounds,List<Radio> rows,List<int?> history,bool trend) {
   g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Color.FromArgb(18,37,51));
   using(Font small=new Font("Segoe UI",9))using(Font title=new Font("Segoe UI",12,FontStyle.Bold))using(Pen grid=new Pen(Color.FromArgb(49,70,83)))using(Brush ink=new SolidBrush(Color.FromArgb(213,230,238))) {
    g.DrawString(trend?"Connected adapter quality - last 60 samples":"Channel crowding - visible BSS entries per reported center channel",title,ink,18,12);
    Rectangle area=new Rectangle(48,48,Math.Max(50,bounds.Width-70),Math.Max(50,bounds.Height-88));
    if(trend) {
     for(int v=0;v<=100;v+=25){float y=area.Bottom-area.Height*v/100f;g.DrawLine(grid,area.Left,y,area.Right,y);g.DrawString(v+"%",small,ink,5,y-7);}
     using(Pen line=new Pen(Color.FromArgb(93,211,174),3)) {PointF? prev=null;for(int i=0;i<history.Count;i++) {if(!history[i].HasValue){prev=null;continue;}PointF point=new PointF(area.Left+(float)i/59*area.Width,area.Bottom-area.Height*history[i].Value/100f);if(prev.HasValue)g.DrawLine(line,prev.Value,point);g.FillEllipse(Brushes.LightGreen,point.X-2,point.Y-2,4,4);prev=point;}}
     g.DrawString("Older samples                                      Newer samples (polls every 5 seconds)",small,ink,area.Left,area.Bottom+10);
    } else {
     var groups=rows.GroupBy(x=>x.Band+"/"+x.Channel).OrderBy(x=>x.First().MHz).ToList();
     if(groups.Count==0){g.DrawString("No entries available. Request a scan or check permissions and adapter state.",small,ink,area.Left,area.Top+20);return;}
     float slot=(float)area.Width/groups.Count;int max=Math.Max(1,groups.Max(x=>x.Count()));
     for(int i=0;i<groups.Count;i++){var group=groups[i];float x=area.Left+i*slot;float h=(float)group.Count()/max*area.Height;using(Brush color=new SolidBrush(Strength(group.Max(v=>v.RSSI))))g.FillRectangle(color,x+3,area.Bottom-h,Math.Max(2,slot-6),h);g.DrawString(group.Count().ToString(),small,ink,x+3,area.Bottom-h-17);if(slot>=27){string label=group.First().Channel==0?"?":group.First().Channel.ToString();if(slot>=90)label+=" / "+group.First().Band;g.DrawString(label,small,ink,x+3,area.Bottom+4);}}
     g.DrawString("Sorted by frequency. Colors: strongest RSSI on that channel; counts are not airtime or measured interference.",small,ink,area.Left,area.Bottom+22);
    }
   }
  }
 }
 public class Lens : Form {
  ComboBox adapters=new ComboBox(),bands=new ComboBox(); Label headline=new Label(),status=new Label();DataGridView table=new DataGridView();Plot trace=new Plot{Trend=true},channels=new Plot();Timer timer=new Timer();Button scan=new Button();List<Radio> all=new List<Radio>();DateTime scanTime;bool pending,loading,demo;
  public Lens(bool demoMode) {
   demo=demoMode;Text="PC Wi-Fi Lens - private, portable, no subscription";MinimumSize=new Size(900,700);Size=new Size(1240,860);StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(12,25,37);ForeColor=Color.FromArgb(220,234,242);Font=new Font("Segoe UI",10);AutoScaleMode=AutoScaleMode.Dpi;
   TableLayoutPanel layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=6,Padding=new Padding(20)};
   layout.RowStyles.Add(new RowStyle(SizeType.Absolute,45));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,64));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,42));layout.RowStyles.Add(new RowStyle(SizeType.Percent,46));layout.RowStyles.Add(new RowStyle(SizeType.Percent,54));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,64));Controls.Add(layout);
   Label title=new Label{Text="Wi-Fi Lens   /   see the radio, keep your data",Dock=DockStyle.Fill,Font=new Font("Segoe UI",19,FontStyle.Bold)};layout.Controls.Add(title,0,0);
   FlowLayoutPanel tools=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=true};adapters.DropDownStyle=ComboBoxStyle.DropDownList;adapters.Width=300;bands.DropDownStyle=ComboBoxStyle.DropDownList;bands.Width=100;bands.Items.AddRange(new object[]{"All bands","2.4 GHz","5 GHz","6 GHz"});bands.SelectedIndex=0;
   scan.Text="Scan nearby";scan.AutoSize=true;Button refresh=new Button{Text="Read cache",AutoSize=true},export=new Button{Text="Save CSV",AutoSize=true};CheckBox auto=new CheckBox{Text="Poll every 5s",Checked=true,AutoSize=true,Padding=new Padding(4,6,0,0)};
   foreach(Button b in new[]{scan,refresh,export}) {b.FlatStyle=FlatStyle.Flat;b.BackColor=Color.FromArgb(93,211,174);b.ForeColor=Color.FromArgb(12,25,37);b.FlatAppearance.BorderSize=0;}
   adapters.ForeColor=Color.Black;bands.ForeColor=Color.Black;
   tools.Controls.AddRange(new Control[]{adapters,bands,scan,refresh,auto,export});layout.Controls.Add(tools,0,1);
   headline.Dock=DockStyle.Fill;headline.Font=new Font("Segoe UI",12,FontStyle.Bold);layout.Controls.Add(headline,0,2);
   table.Dock=DockStyle.Fill;table.ReadOnly=true;table.AllowUserToAddRows=false;table.AllowUserToDeleteRows=false;table.SelectionMode=DataGridViewSelectionMode.FullRowSelect;table.MultiSelect=false;table.RowHeadersVisible=false;table.BackgroundColor=Color.FromArgb(18,37,51);table.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;table.EnableHeadersVisualStyles=false;table.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(37,64,79);table.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;table.DefaultCellStyle.BackColor=Color.FromArgb(18,37,51);table.DefaultCellStyle.ForeColor=Color.FromArgb(220,234,242);table.DefaultCellStyle.SelectionBackColor=Color.FromArgb(42,91,105);table.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(25,45,59);
   foreach(string name in new[]{"Network / SSID","BSSID (radio)","Band","Channel","MHz","RSSI dBm","Quality %","Connected"})table.Columns.Add(name,name);foreach(DataGridViewColumn column in table.Columns)column.SortMode=DataGridViewColumnSortMode.Automatic;layout.Controls.Add(table,0,3);
   SplitContainer charts=new SplitContainer{Dock=DockStyle.Fill,Orientation=Orientation.Horizontal};charts.Panel1.Controls.Add(trace);charts.Panel2.Controls.Add(channels);trace.Dock=DockStyle.Fill;channels.Dock=DockStyle.Fill;layout.Controls.Add(charts,0,4);
   status.Dock=DockStyle.Fill;status.Font=new Font("Segoe UI",9);layout.Controls.Add(status,0,5);
   bands.SelectedIndexChanged+=(s,e)=>ShowRows();adapters.SelectedIndexChanged+=(s,e)=>{if(!loading){trace.History.Clear();UpdateReading();}};
   refresh.Click+=(s,e)=>UpdateReading();scan.Click+=(s,e)=>{if(demo){UpdateReading();return;}try{Adapter a=adapters.SelectedItem as Adapter;if(a==null)return;Native.Scan(a.Id);pending=true;scanTime=DateTime.Now;scan.Enabled=false;status.Text="Scan requested. Windows scans asynchronously; reading its cache after a few seconds. No network join or configuration change.";}catch(Exception ex){status.Text=Native.Error(ex);}};
   export.Click+=(s,e)=>Save();
   timer.Interval=5000;timer.Tick+=(s,e)=>{bool ready=pending&&DateTime.Now-scanTime>TimeSpan.FromSeconds(3);if(ready){pending=false;scan.Enabled=true;}if(ready||auto.Checked)UpdateReading();};
   FormClosed+=(s,e)=>timer.Dispose();Shown+=(s,e)=>{charts.SplitterDistance=Math.Max(80,charts.Height/2);LoadAdapters();timer.Start();};
  }
  void LoadAdapters() {loading=true;try{adapters.Items.Clear();if(demo)adapters.Items.Add(new Adapter{Name="DEMO - fictional adapter",Id=Guid.Empty});else foreach(Adapter a in Native.Adapters())adapters.Items.Add(a);if(adapters.Items.Count>0)adapters.SelectedIndex=0;else{headline.Text="No Wi-Fi adapter found.";status.Text="Ethernet alone cannot measure Wi-Fi. Check adapter, driver, radio state, and WLAN service.";}}catch(Exception e){status.Text=Native.Error(e);}finally{loading=false;}UpdateReading();}
  public static List<Radio> Demo() {return new List<Radio>{new Radio{SSID="Home demo",BSSID="02:00:00:00:00:01",Band="5 GHz",Channel=36,MHz=5180,RSSI=-53,Quality=91,Current=true},new Radio{SSID="Studio demo",BSSID="02:00:00:00:00:02",Band="2.4 GHz",Channel=6,MHz=2437,RSSI=-67,Quality=66},new Radio{SSID="Guest demo",BSSID="02:00:00:00:00:03",Band="2.4 GHz",Channel=6,MHz=2437,RSSI=-78,Quality=44},new Radio{SSID="Workshop demo",BSSID="02:00:00:00:00:04",Band="2.4 GHz",Channel=11,MHz=2462,RSSI=-71,Quality=58},new Radio{SSID="New radio demo",BSSID="02:00:00:00:00:05",Band="6 GHz",Channel=5,MHz=5975,RSSI=-61,Quality=78}};}
  void UpdateReading() {if(loading)return;try{
   Adapter a=adapters.SelectedItem as Adapter;if(a==null)return;Sample result=demo?new Sample{Radios=Demo(),ConnectedQuality=91}:Native.Read(a.Id);all=result.Radios;
   Radio connected=all.FirstOrDefault(x=>x.Current);headline.Text=(demo?"DEMO DATA | ":"")+(result.ConnectedQuality.HasValue?"Connected quality: "+result.ConnectedQuality+"%":"Not associated, or current connection details unavailable")+(connected!=null?" | cached RSSI: "+connected.RSSI+" dBm | "+connected.Band+" channel "+connected.Channel:"");
   trace.History.Add(result.ConnectedQuality);if(trace.History.Count>60)trace.History.RemoveAt(0);trace.Invalidate();ShowRows();
   status.Text=(demo?"DEMO - fictional measurements. ":"Read at "+DateTime.Now.ToString("HH:mm:ss")+". ")+all.Count+" visible BSS entries in Windows cache. Cache can be stale; Scan nearby requests an update.\n"+(result.Message.Length>0?result.Message:"No Internet tests, telemetry, joins, or configuration changes. Channel chart counts radios, not utilization; widths/overlap are not modeled.");
  }catch(Exception e){all.Clear();ShowRows();trace.History.Add(null);if(trace.History.Count>60)trace.History.RemoveAt(0);trace.Invalidate();headline.Text="Wi-Fi information unavailable";status.Text=Native.Error(e);}}
  void ShowRows() {List<Radio> rows=all.Where(x=>bands.SelectedIndex==0||x.Band==(string)bands.SelectedItem).ToList();table.Rows.Clear();foreach(Radio x in rows){int i=table.Rows.Add(x.SSID,x.BSSID,x.Band,x.Channel==0?"?":x.Channel.ToString(),x.MHz,x.RSSI,x.Quality,x.Current?"Yes":"");if(x.Current)table.Rows[i].DefaultCellStyle.ForeColor=Color.FromArgb(93,211,174);}channels.Radios=rows;channels.Invalidate();}
  public static string CsvCell(string text) {if(text.Length>0&&"=+-@".IndexOf(text[0])>=0)text="'"+text;return "\""+text.Replace("\"","\"\"")+"\"";}
  void Save() {using(SaveFileDialog d=new SaveFileDialog{Filter="CSV file|*.csv",FileName="wifi-lens.csv"})if(d.ShowDialog(this)==DialogResult.OK)try{StringBuilder b=new StringBuilder("Captured,SSID,BSSID,Band,Channel,MHz,RSSI_dBm,Quality_percent,Connected\r\n");foreach(Radio x in all)b.AppendLine(string.Join(",",new[]{CsvCell(DateTimeOffset.Now.ToString("o")),CsvCell(x.SSID),CsvCell(x.BSSID),CsvCell(x.Band),x.Channel.ToString(),x.MHz.ToString(),x.RSSI.ToString(),x.Quality.ToString(),x.Current.ToString()}));File.WriteAllText(d.FileName,b.ToString(),new UTF8Encoding(true));status.Text="Saved locally. CSV contains nearby network identifiers; review before sharing.";}catch(Exception e){status.Text=e.Message;}}
 }
 public static class Program {
  [STAThread] public static void Main(string[] args) {
   if(args.Contains("--self-test")) {SelfTest(args.Length>1?args[args.Length-1]:Environment.CurrentDirectory);return;}
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Lens(args.Contains("--demo")));
  }
  static void Assert(bool x,string text) {if(!x)throw new Exception(text);}
  static void SelfTest(string folder) {
   Assert(Native.Channel(2412)==1&&Native.Channel(2484)==14&&Native.Channel(5180)==36&&Native.Channel(5975)==5&&Native.Channel(5935)==2&&Native.Channel(1234)==0,"Channel mapping");
   Assert(Native.Band(2437)=="2.4 GHz"&&Native.Band(5180)=="5 GHz"&&Native.Band(5975)=="6 GHz","Band mapping");Assert(Lens.CsvCell("=test").StartsWith("\"'="),"CSV formula protection");
   IntPtr entry=Marshal.AllocHGlobal(Native.BssSize);try{byte[] zero=new byte[Native.BssSize];Marshal.Copy(zero,0,entry,zero.Length);byte[] ssid=Encoding.UTF8.GetBytes("Test SSID");Marshal.WriteInt32(entry,0,ssid.Length);Marshal.Copy(ssid,0,IntPtr.Add(entry,4),ssid.Length);Marshal.WriteInt32(entry,56,-67);Marshal.WriteInt32(entry,60,66);Marshal.WriteInt32(entry,92,2437000);Radio row=Native.ParseBss(entry);Assert(row.SSID=="Test SSID"&&row.RSSI==-67&&row.Quality==66&&row.Channel==6,"BSS ABI fields");Marshal.WriteInt32(entry,0,33);bool rejected=false;try{Native.ParseBss(entry);}catch(InvalidDataException){rejected=true;}Assert(rejected,"Malformed SSID");}finally{Marshal.FreeHGlobal(entry);}
   Directory.CreateDirectory(folder);using(Bitmap bitmap=new Bitmap(1120,560))using(Graphics g=Graphics.FromImage(bitmap)){Plot.Render(g,new Rectangle(0,0,1120,560),Lens.Demo(),new List<int?>(),false);bitmap.Save(Path.Combine(folder,"wifi-lens-channel-preview.png"));}
   File.WriteAllText(Path.Combine(folder,"self-test-result.txt"),"PASS: channel/band mappings, UTF-8 SSID decoding, BSS ABI field offsets, malformed SSID rejection, CSV formula protection, and offline chart rendering. No live network data collected.\r\n");
  }
 }
}
