using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO.Ports;
using System.Diagnostics;
using System.Threading;
using System.Globalization;
using System.Runtime.InteropServices;

class Muhtas : Form {
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
 static bool Down(Keys k){return (GetAsyncKeyState((int)k)&0x8000)!=0;}
 static Color C(string h){return ColorTranslator.FromHtml("#"+h);}
 static readonly Color bg=C("0E1721"),card=C("182633"),ink=C("F1F6F8"),dim=C("A8BDCB"),mint=C("5BE2C0"),red=C("FF827B"),soft=C("263B4C");
 readonly Stopwatch clock=Stopwatch.StartNew();
 long Now {get{return clock.ElapsedMilliseconds;}}
 long last=-10000,lastImu=-10000,started,openAt;
 SerialPort port; bool busy,armed,requested,sent,remote,ready,imu,focused;
 int level=1,speed,turn,held; readonly int[] limits={0,12,18,25,32,40};
 double[] axes=new double[9]; string msg="Bağlanmak için HC-05 portunu seç.",buf="";
 ComboBox ports=new ComboBox(); TurnTrial trial; Button trialBtn; Button link,arm,stop; CheckBox rev,flip,steerOnly;
 int leftSpan=30,rightSpan=30;
 Button leftMinus,leftPlus,rightMinus,rightPlus;
 static int Steering(int keys,int left,int right,bool invert){
  int side=Axis(keys,8,4);
  return side*(side<0?left:right)*(invert?-1:1);
 }
 static int Throttle(int keys,int cap,bool invert,bool calibration){
  return calibration?0:Axis(keys,1,2)*cap*(invert?-1:1);
 }
 void Adjust(bool left,int delta){
  if(armed||requested||remote)return;
  if(left)leftSpan=Math.Max(10,Math.Min(50,leftSpan+delta));
  else rightSpan=Math.Max(10,Math.Min(50,rightSpan+delta));
  msg="Sınır güncellendi. Direksiyonu yüksüz dene. Zorlanırsa aralığı daralt.";
  Invalidate();
 }
 readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
 static Font F(float sz,bool b=false){return new Font("Segoe UI",sz,b?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
 Button Btn(string title,int x,int y,int width,int height,Color back,Color fore,EventHandler click){
  Button b=new Button{Text=title,Bounds=new Rectangle(x,y,width,height),FlatStyle=FlatStyle.Flat,BackColor=back,ForeColor=fore,Font=F(15,true),TabStop=false,Cursor=Cursors.Hand};
  b.FlatAppearance.BorderSize=0;b.Click+=click;Controls.Add(b);return b;
 }
 CheckBox Opt(string title,int x){var b=new CheckBox{Text=title,Location=new Point(x,419),Size=new Size(166,25),BackColor=card,ForeColor=dim,Font=F(13),TabStop=false};Controls.Add(b);return b;}
 public Muhtas(){
  Text="MÜHTAS   •   Araç kumandası";BackColor=bg;ForeColor=ink;DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;
  ClientSize=new Size(926,655);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;KeyPreview=true;
  ports.DropDownStyle=ComboBoxStyle.DropDownList;ports.Font=F(15);ports.SetBounds(608,32,122,33);ports.TabStop=false;Controls.Add(ports);
  RefreshPorts();ports.DropDown+=delegate{RefreshPorts();};
  link=Btn("Bağlan",744,26,154,40,soft,ink,delegate{if(port!=null)CloseLink("Bağlantı kapandı.");else Connect();});
  arm=Btn("Sürüşü aç",28,543,225,56,mint,bg,delegate{Request();});
  stop=Btn("DUR  /  SPACE",611,543,287,56,red,bg,delegate{LockNow("Durduruldu. Yeniden açmak için tuşları bırak.");});
  trialBtn=Btn("Sağ deneyi   •   %25   /   1 + 2 sn",265,543,334,56,C("FFC772"),bg,delegate{BeginTrial();});
  trialBtn.Enabled=false;
  rev=Opt("Motor yönünü tersle",48);flip=Opt("Direksiyonu tersle",224);
  leftMinus=Btn("−",132,481,36,39,soft,ink,delegate{Adjust(true,-2);});
  leftPlus=Btn("+",268,481,36,39,soft,ink,delegate{Adjust(true,2);});
  rightMinus=Btn("−",423,481,36,39,soft,ink,delegate{Adjust(false,-2);});
  rightPlus=Btn("+",559,481,36,39,soft,ink,delegate{Adjust(false,2);});
  steerOnly=Opt("Sadece direksiyon",653);steerOnly.SetBounds(637,479,235,40);
  steerOnly.BackColor=bg;steerOnly.Font=F(15,true);steerOnly.ForeColor=mint;
  steerOnly.CheckedChanged+=delegate{msg=steerOnly.Checked?"Kalibrasyon açık. W ve S devre dışı. Yalnızca A ve D çalışır.":"Motor komutları sürüş açılınca etkinleşir.";};
  Deactivate+=delegate{focused=false;if(requested||armed)LockNow("Odak kayboldu. Sürüş kilitlendi.");};
  Activated+=delegate{focused=true;};
  FormClosing+=delegate{CloseLink("Kapandı");};
  timer.Interval=15;timer.Tick+=delegate{TickDrive();};timer.Start();

 }
 protected override bool ProcessCmdKey(ref Message m,Keys data){
  Keys k=data&Keys.KeyCode;
  if(k==Keys.Space||k==Keys.Escape){LockNow("Acil durdurma. Sürüş kilitlendi.");return true;}
  if(trial!=null && (k==Keys.W||k==Keys.A||k==Keys.S||k==Keys.D)){LockNow("Manuel müdahale. Deney iptal edildi.");return true;}
  if(trial!=null && k>=Keys.D1 && k<=Keys.D5)return true;
  if(k>=Keys.D1&&k<=Keys.D5){level=(int)k-(int)Keys.D0;Invalidate();return true;}
  if(k==Keys.Enter)return true;
  return base.ProcessCmdKey(ref m,data);
 }
 void RefreshPorts(){
  string old=ports.Text;
  string[] names=SerialPort.GetPortNames();
  Array.Sort(names);
  ports.Items.Clear();ports.Items.AddRange(names);
  if(Array.IndexOf(names,old)>=0)ports.SelectedItem=old;
  else if(names.Length==1)ports.SelectedIndex=0;
 }
 void Connect(){
  if(busy)return; if(ports.Text==""){msg="Listeden HC-05 giden COM portunu seç.";Invalidate();return;}
  string name=ports.Text;busy=true;ports.Enabled=link.Enabled=false;msg="Bluetooth bağlantısı kuruluyor…";Invalidate();
  ThreadPool.QueueUserWorkItem(delegate{
   var p=new SerialPort(name,9600){ReadTimeout=80,WriteTimeout=80,NewLine="\n"};
   bool ok=false;try{p.Open();p.Write("!\n");ok=true;}catch{}
   if(IsDisposed||!IsHandleCreated){p.Dispose();return;}
   BeginInvoke((Action)delegate{busy=false;link.Enabled=true;
    if(!ok){p.Dispose();ports.Enabled=true;msg="Port açılamadı. Seri Monitör’ü kapatıp tekrar bağlan.";Invalidate();return;}
    port=p;link.Text="Bağlantıyı kes";buf="";last=lastImu=-10000;openAt=Now;msg="Kart yanıtı bekleniyor…";});
  });
 }
 void CloseLink(string why){
  LockNow(why);var old=port;port=null;remote=ready=imu=false;last=lastImu=-10000;
  if(old!=null)ThreadPool.QueueUserWorkItem(delegate{try{old.Dispose();}catch{}});
  link.Text="Bağlan";ports.Enabled=true;Invalidate();
 }
 bool CanTrial(){
  return trial==null && ready && armed && remote && focused && ActiveForm==this &&
   !steerOnly.Checked && speed==0 && turn==0 && KeysHeld()==0 && !Down(Keys.Space) && Now-last<200;
 }
 void BeginTrial(){
  if(!CanTrial())return;
  trial=new TurnTrial(Now,Steering(8,leftSpan,rightSpan,flip.Checked),Throttle(1,25,rev.Checked,false));
  level=3;trialBtn.Enabled=false;msg="Direksiyon sağa ayarlanıyor. SPACE ile iptal.";
 }
 void LockNow(string why,bool complete=false){
  armed=requested=sent=false;held=0;msg=why;
  try{if(port!=null)port.Write("!\n");}catch{complete=false;msg="Durdurma iletilemedi. Kartın durumunu kontrol et.";}
  if(trial!=null){
   var done=trial;trial=null;level=1;
   try{done.Save(complete);}catch{msg+=" CSV yazılamadı.";}
  }
  Invalidate();
 }
 int KeysHeld(){
  if(!focused||ActiveForm!=this||WindowState==FormWindowState.Minimized)return 0;
  return (Down(Keys.W)?1:0)|(Down(Keys.S)?2:0)|(Down(Keys.A)?4:0)|(Down(Keys.D)?8:0);
 }
 void Request(){
  if(armed||requested){LockNow("Sürüş kapalı.");return;}
  if(!ready||remote||KeysHeld()!=0||Down(Keys.Space)){msg="Önce WASD ve boşluk tuşlarını bırak.";return;}
  requested=true;started=Now;sent=false;level=1;msg="Karttan onay bekleniyor…";
 }
 public static string Frame(char op,uint tag,int throttle,int steer){
  string p=op+","+tag+","+throttle+","+steer;int c=0;
  foreach(char b in p){c^=b;for(int j=0;j<8;j++)c=((c&128)!=0?(c<<1)^7:c<<1)&255;}
  return p+"*"+c.ToString("X2")+"\n";
 }
 static int Axis(int h,int plus,int minus){return ((h&plus)!=0?1:0)-((h&minus)!=0?1:0);}
 void ReadLine(string line){
  var a=line.Trim().Split(',');
  if(a.Length==10&&a[0]=="I"){
   for(int j=0;j<9;j++){short v;if(!short.TryParse(a[j+1],out v))return;axes[j]=v/(j<3?100.0:16.0);}
   lastImu=Now;imu=true;if(trial!=null)trial.Sample(Now,axes);return;
  }
  if(a[0]=="I"){imu=false;return;}
  uint tag;int state,pwm,angle;
  if(a.Length!=5||a[0]!="Q2"||!uint.TryParse(a[1],out tag)||!int.TryParse(a[2],out state)||!int.TryParse(a[3],out pwm)||!int.TryParse(a[4],out angle))return;
  if(!ready)msg="Bağlandı. İlk denemede tekerlekleri yerden kaldır.";
  ready=true;last=Now;remote=state==1;speed=pwm;turn=angle;
  if(trial!=null)trial.Report(Now,tag,remote,speed,turn);
  if(remote&&!requested&&!armed){LockNow("Kart kilitleniyor…");return;}
  if(armed&&!remote){LockNow("Kart sürüşü kapattı. Bağlantıyı kontrol et.");return;}
  if(requested&&sent&&remote){armed=true;requested=false;msg=steerOnly.Checked?"Kalibrasyon: A ve D ile dene. Sınırı değiştirmek için SPACE.":"WASD tuşlarına basılı tut. Bıraktığında gaz kesilir.";}
  if(!focused||ActiveForm!=this||Down(Keys.Space)){if(armed||requested)LockNow("Sürüş kilitlendi.");return;}
  held=KeysHeld();
  if(requested&&!sent){
   if(held!=0){LockNow("WASD tuşlarını bırakıp tekrar dene.");return;}
   port.Write(Frame('A',tag,0,0));sent=true;
  }else if(armed){
   int gas=Throttle(held,limits[level],rev.Checked,steerOnly.Checked);
   int wheel=Steering(held,leftSpan,rightSpan,flip.Checked);
   if(trial!=null){
    if(held!=0||steerOnly.Checked||!trial.Output(Now,out gas,out wheel)){
     LockNow("Deney durdu. Komut veya kart yanıtını kontrol et.");return;
    }
    held=(gas!=0?1:0)|(wheel!=0?8:0);
   }
   port.Write(Frame('D',tag,gas,wheel));
  }
 }
 long drawn;
 void TickDrive(){
  if(port!=null)try{
   if((armed||requested)&&(!focused||ActiveForm!=this||Down(Keys.Space)||Now-last>260))LockNow("Bağlantı veya odak kayboldu. Sürüş kilitlendi.");
   if(trial!=null){
    long now=Now;int phase=trial.Phase(now);
    if(KeysHeld()!=0||Down(Keys.Escape))LockNow("Deney iptal edildi.");
    else if(phase==3){
     bool ok=trial.StraightSeen;
     LockNow(ok?"Deney bitti. Gaz kesildi. Kayıt: Belgeler / Muhtas / Deneyler":"Düz sürüş teyit edilemedi. Deney durduruldu.",ok);
    }else{
     msg=phase==0?"Direksiyon sağa ayarlanıyor. SPACE ile iptal.":phase==1?"Sağa dönüş   •   Hedef %25   •   SPACE ile iptal":"Düz sürüş   •   Hedef %25   •   SPACE ile iptal";
    }
   }
   if(requested&&Now-started>650)LockNow("Kart onay vermedi. Tekrar dene.");
   if(port.BytesToRead>0){
    buf+=port.ReadExisting();int n;
    while((n=buf.IndexOf('\n'))>=0){string row=buf.Substring(0,n);buf=buf.Substring(n+1);ReadLine(row);}
    if(buf.Length>256)buf="";
   }
   if(Now-Math.Max(last,openAt)>2300)CloseLink("Karttan yanıt yok. Gücü ve COM portunu kontrol et.");
  }catch{CloseLink("Bluetooth bağlantısı kesildi. Sürüş kilitlendi.");}
  if(Now-drawn<60)return;drawn=Now;
  ready=port!=null&&Now-last<260;imu=imu&&Now-lastImu<1200;
  trialBtn.Enabled=CanTrial();
  trialBtn.Text=trial==null?"Sağ deneyi   •   %25   /   1 + 2 sn":"Deney   •   "+(Math.Max(0,TurnTrial.End-trial.Age(Now))/1000.0).ToString("0.0")+" sn";
  arm.Enabled=ready||armed||requested;arm.Text=armed||requested?"Sürüşü kilitle":"Sürüşü aç";
  string title="MÜHTAS   •   "+(ready?ports.Text+"   |   "+(imu?"BNO055 canlı":"Sensör bekleniyor")+"   |   "+(armed?"Sürüş açık":"Kilitli"):"Araç kumandası");if(Text!=title)Text=title;
  bool tune=!armed&&!requested&&!remote;
  rev.Enabled=flip.Enabled=steerOnly.Enabled=tune;
  leftMinus.Enabled=tune&&leftSpan>10;leftPlus.Enabled=tune&&leftSpan<50;
  rightMinus.Enabled=tune&&rightSpan>10;rightPlus.Enabled=tune&&rightSpan<50;Invalidate();
 }
 protected override void OnMouseDown(MouseEventArgs e){
  base.OnMouseDown(e);if(trial==null&&e.Y>=359&&e.Y<=404&&e.X>=48&&e.X<393)level=1+(e.X-48)/69;
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
  Action<int,int,int,int,Color> box=(x,y,width,height,c)=>{using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,width,height);};
  Action<string,int,int,int,Color,bool> txt=(str,x,y,size,c,bold)=>{using(var f=F(size,bold))using(var b=new SolidBrush(c))g.DrawString(str,f,b,x,y);};
  txt("MÜHTAS",25,19,27,ink,true);txt("ARAÇ KUMANDASI",28,54,11,dim,true);
  txt(ready?"●  HC-05  /  9600 baud":busy?"●  Bağlanıyor":"●  Bağlantı bekleniyor",227,34,15,ready?mint:dim,true);
  box(28,92,386,374,card);box(430,92,468,374,card);
  txt(armed?"SÜRÜŞ AÇIK":requested?"ONAY BEKLENİYOR":"SÜRÜŞ KİLİTLİ",46,109,15,armed?mint:dim,true);
  txt(ready?"PWM  "+speed+" %":"PWM  —",297,109,14,ink,true);
  string[] names={"W","S","A","D"};int[] xs={186,186,110,262};
  for(int j=0;j<4;j++){int x=xs[j],y=j==0?154:224;bool on=armed&&(held&(1<<j))!=0;
   box(x,y,68,60,on?mint:soft);txt(names[j],x+21,y+12,24,on?bg:ink,true);}
  txt("İleri / geri     •     Sol / sağ",127,293,14,dim,false);
  txt("GAZ SINIRI    /    1 – 5",46,332,13,dim,true);
  for(int i=1;i<=5;i++){int x=48+(i-1)*69;box(x,361,64,41,i==level?mint:soft);txt("%"+limits[i],x+14,371,15,i==level?bg:ink,true);}
  txt("BNO055   /   HAM ÖLÇÜMLER",450,109,15,ink,true);txt(imu?"●  CANLI":"●  BEKLİYOR",780,110,13,imu?mint:dim,true);
  for(int i=0;i<3;i++)txt("XYZ"[i].ToString(),632+i*91,162,14,dim,true);
  string[] sensors={"İvme","Manyetik alan","Açısal hız"};string[] units={"m/s²","µT","°/s"};
  for(int i=0;i<3;i++){int y=192+i*68;box(452,y,422,1,soft);txt(sensors[i],450,y+9,15,ink,true);txt(units[i],451,y+31,13,dim,false);
   for(int j=0;j<3;j++)txt(imu?axes[i*3+j].ToString("0.00",CultureInfo.InvariantCulture):"—",605+j*91,y+17,16,ink,true);}
  box(452,396,422,1,soft);txt("Direksiyon komutu",451,414,14,dim,false);
  txt(!ready||!remote?"Kapalı":(turn==0?"Merkez":(turn>0)!=flip.Checked?"Sağ":"Sol")+"  "+(1500-turn*10)+" µs",693,412,16,ink,true);
  int polarity=flip.Checked?-1:1;
  txt("SOL  /  A",32,490,15,dim,true);txt((1500+leftSpan*10*polarity)+" µs",182,490,16,ink,true);
  txt("SAĞ  /  D",324,490,15,dim,true);txt((1500-rightSpan*10*polarity)+" µs",472,490,16,ink,true);
  txt(msg,26,615,15,ink,false);txt("BAĞLANTI SINIRI   300 ms",700,616,12,dim,true);
 }
 [STAThread] static void Main(string[] args){
  if(args.Length>0&&args[0]=="test"){
   if(!TurnTrial.Test())Environment.Exit(3);
   if(Axis(3,1,2)!=0||Axis(0,1,2)!=0||Axis(2,1,2)!=-1||Axis(1,1,2)!=1||Axis(8,8,4)!=1)Environment.Exit(1);
   if(Steering(4,30,40,false)!=-30||Steering(8,30,40,false)!=40||Steering(12,30,40,false)!=0||Steering(4,30,40,true)!=30||Throttle(1,12,false,false)!=12||Throttle(2,12,false,false)!=-12||Throttle(1,12,false,true)!=0)Environment.Exit(2);
   System.IO.Directory.CreateDirectory("work");
   System.IO.File.WriteAllLines("work/frames.txt",new string[]{Frame('A',1000,0,0).Trim(),Frame('D',1085,12,30).Trim(),Frame('D',1170,0,0).Trim(),Frame('D',1255,-12,-30).Trim(),Frame('D',1770,-12,0).Trim()});return;
  }
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Muhtas());
 }
}
