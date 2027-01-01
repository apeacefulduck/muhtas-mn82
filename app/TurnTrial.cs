using System;
using System.IO;
using System.Globalization;
using System.Text;

// PC-timed experiment. Each output still needs a fresh Q2 tag from the car.
sealed class TurnTrial {
 public const int Settle=500, Curve=1000, Straight=2000, End=Settle+Curve+Straight;
 public readonly int Wheel;
 public readonly int Gas;
 readonly long start;
 readonly StringBuilder rows=new StringBuilder();
 public bool SteeringSeen,CurveSeen,StraightSeen;
 public TurnTrial(long now,int wheel,int gas){
  start=now;Wheel=wheel;Gas=gas;
  rows.AppendLine("pc_ms,phase,packet,board_query_ms,armed,pwm_reported,steer_us_reported,ax_m_s2,ay_m_s2,az_m_s2,mx_uT,my_uT,mz_uT,gx_deg_s,gy_deg_s,gz_deg_s");
 }
 public long Age(long now){return now-start;}
 public int Phase(long now){
  long age=Age(now);
  return age<Settle?0:age<Settle+Curve?1:age<End?2:3;
 }
 public bool Output(long now,out int gas,out int wheel){
  int phase=Phase(now);
  gas=0;wheel=0;
  if(phase==3 || (phase>=1&&!SteeringSeen) || (phase==2&&!CurveSeen))return false;
  if(phase<2)wheel=Wheel;
  if(phase>0)gas=Gas;
  return true;
 }
 public void Report(long now,uint tag,bool remote,int pwm,int angle){
  if(remote && pwm==0 && angle==Wheel && Phase(now)==0)SteeringSeen=true;
  if(remote && Math.Sign(pwm)==Math.Sign(Gas)){
   if(Phase(now)==1 && angle==Wheel)CurveSeen=true;
   if(Phase(now)==2 && angle==0)StraightSeen=true;
  }
  rows.AppendLine(Age(now)+","+Phase(now)+",Q2,"+tag+","+(remote?1:0)+","+pwm+","+(remote?(1500-angle*10).ToString():"")+",,,,,,,,,");
 }
 public void Sample(long now,double[] a){
  rows.Append(Age(now)+","+Phase(now)+",I,,,,");
  foreach(double x in a)rows.Append(","+x.ToString("0.####",CultureInfo.InvariantCulture));
  rows.AppendLine();
 }
 public void Save(bool complete){
  string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"Muhtas","Deneyler");
  Directory.CreateDirectory(folder);
  string name=DateTime.Now.ToString("yyyyMMdd_HHmmss_fff",CultureInfo.InvariantCulture)+"_sag_"+(1500-Wheel*10)+"us_"+(complete?"tam":"iptal")+".csv";
  File.WriteAllText(Path.Combine(folder,name),rows.ToString(),new UTF8Encoding(true));
 }
 public static bool Test(){
  int g,w;
  var t=new TurnTrial(100,40,25);
  if(!t.Output(599,out g,out w)||g!=0||w!=40||t.Output(600,out g,out w))return false;
  t.Report(400,233,true,0,40);
  if(!t.Output(600,out g,out w)||g!=25||w!=40||t.Output(1600,out g,out w))return false;
  t.Report(1000,823,true,16,40);
  if(!t.Output(1599,out g,out w)||w!=40||g!=25)return false;
  if(!t.Output(1600,out g,out w)||w!=0||g!=25)return false;
  t.Report(1800,1623,true,25,0);
  t.Sample(2000,new double[9]);
  foreach(var row in t.rows.ToString().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries))if(row.Split(',').Length!=16)return false;
  return t.StraightSeen && t.Output(3599,out g,out w)&&w==0&&g==25&&!t.Output(3600,out g,out w)&&g==0&&w==0;
 }
}
