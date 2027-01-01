#include <Wire.h>
#include <HardwareTimer.h>
#include <IWatchdog.h>
#include <string.h>
#define bt Serial
HardwareTimer motor(TIM2), servo(TIM3);
constexpr uint32_t gate=PB12,ren=PB0,len=PB1;
uint8_t addr=0;
bool armed=false;
// A newer poll does not invalidate a reply already in transit.
// Store newest first. Consuming a token retires it and all older tokens.
uint32_t pending[3];
uint8_t pendingCount=0;
void noteQuery(uint32_t tag){
  pending[2]=pending[1];pending[1]=pending[0];pending[0]=tag;
  if(pendingCount<3)++pendingCount;
}
bool acceptReply(uint32_t tag,uint32_t now){
  for(uint8_t i=0;i<pendingCount;++i){
    if(pending[i]==tag){
      pendingCount=i;
      return uint32_t(now-tag)<=200;
    }
  }
  return false;
}
uint32_t lastRx=0,lastQuery=0,lastSensor=0,neutralSince=0;
int actual=0,turn=0,previousSign=0;
char input[42]; unsigned used=0;
bool discard=false;
// Both enable lines and the buffer are off whenever throttle is zero.
void coast(){
  digitalWrite(gate,LOW);digitalWrite(ren,LOW);digitalWrite(len,LOW);
  motor.setCaptureCompare(1,0,PERCENT_COMPARE_FORMAT);
  motor.setCaptureCompare(2,0,PERCENT_COMPARE_FORMAT);
  if(actual) neutralSince=millis();
  actual=0;
}
void lockDrive(){
  coast();armed=false;turn=0;pendingCount=0;
  servo.setCaptureCompare(1,0,MICROSEC_COMPARE_FORMAT);
}
void drive(int speed,int angle){
  // MN82: positive drive uses LPWM. Positive steering (right) shortens the pulse.
  // Steering units are 10 us, not degrees. Never exceed 1000..2000 us.
  turn=angle;
  servo.setCaptureCompare(1,1500-angle*10,MICROSEC_COMPARE_FORMAT);
  int sign=(speed>0)-(speed<0);
  if(!speed || (actual && sign!=previousSign)){coast();return;}
  if(previousSign && sign!=previousSign && millis()-neutralSince<500)return;
  previousSign=sign;
  int duty=min(abs(speed),abs(actual)+4);
  motor.setCaptureCompare(sign>0?1:2,0,PERCENT_COMPARE_FORMAT);
  motor.setCaptureCompare(sign>0?2:1,duty,PERCENT_COMPARE_FORMAT);
  digitalWrite(ren,HIGH);digitalWrite(len,HIGH);digitalWrite(gate,HIGH);
  actual=sign*duty;
}
uint8_t check(const char *p){
  uint8_t c=0;
  while(*p){c^=*p++;for(int i=0;i<8;i++)c=(c&128)?(c<<1)^7:c<<1;}
  return c;
}
void receiveLine(){
  input[used]=0;
  char *star=strchr(input,'*');
  if(!star||strlen(star)!=3){lockDrive();return;}
  *star=0;
  char code[4];snprintf(code,sizeof(code),"%02X",check(input));
  char op,end; unsigned long tag;int speed,angle;
  if(strcmp(star+1,code)||sscanf(input,"%c,%10lu,%3d,%3d%c",&op,&tag,&speed,&angle,&end)!=4 ||
     speed < -40 || speed>40 || angle < -50 || angle>50){lockDrive();return;}
  if(!acceptReply(tag,millis()))return;

  if(op=='A' && !armed && !speed && !angle){armed=true;lastRx=millis();return;}
  if(op!='D'||!armed||millis()-lastRx>=300){lockDrive();return;}
  lastRx=millis();drive(speed,angle);
}
void service(){
  if(armed && millis()-lastRx>=300)lockDrive();
  for(int n=0;n<64 && bt.available();n++){
    char c=bt.read();
    if(c=='!'){lockDrive();used=0;discard=false;}
    else if(c=='\n'){if(used&&!discard)receiveLine();used=0;discard=false;}
    else if(c!='\r'){
      if(c<32||c>126||used>=sizeof(input)-1){discard=true;lockDrive();}
      else input[used++]=c;
    }
  }
}
bool putReg(uint8_t a,uint8_t r,uint8_t v){
  Wire.beginTransmission(a); Wire.write(r); Wire.write(v);
  return Wire.endTransmission()==0;
}
bool getReg(uint8_t a,uint8_t r,uint8_t *p,uint8_t n){
  Wire.beginTransmission(a); Wire.write(r);
  if(Wire.endTransmission(false)!=0) return false;
  if(Wire.requestFrom(a,n)!=n) return false;
  for(uint8_t i=0;i<n;i++) p[i]=Wire.read();
  return true;
}
uint8_t findBno(){
  for(uint8_t a=0x28;a<=0x29;a++){
    uint8_t id=0, mode=0;
    if(!getReg(a,0,&id,1)||id!=0xA0) continue;
    if(!putReg(a,0x3D,0)) continue;
    delay(30);
    if(!putReg(a,7,0)||!putReg(a,0x3E,0)) continue;
    delay(15);
    if(!putReg(a,0x3B,0)||!putReg(a,0x3D,7)) continue;
    delay(100);
    if(getReg(a,0x3D,&mode,1)&&mode==7) return a;
  }
  return 0;
}

void setup(){
  pinMode(gate,OUTPUT);digitalWrite(gate,LOW);
  pinMode(ren,OUTPUT);digitalWrite(ren,LOW);pinMode(len,OUTPUT);digitalWrite(len,LOW);
  motor.setPWM(1,PA0,16000,0);motor.setPWM(2,PA1,16000,0);
  servo.setPWM(1,PA6,50,0);lockDrive();
  pinMode(PA7,INPUT);bt.setRx(PA10);bt.setTx(PA9);bt.begin(9600);
  Wire.setSCL(PB6);Wire.setSDA(PB7);Wire.begin();Wire.setClock(100000);
  delay(850);addr=findBno();IWatchdog.begin(250000);
}
void loop(){
  service();IWatchdog.reload();
  uint32_t t=millis();
  if(t-lastQuery>=85){
    lastQuery=t;noteQuery(t);
    char q[48];snprintf(q,sizeof(q),"Q2,%lu,%d,%d,%d", (unsigned long)t,int(armed),actual,turn);
    bt.println(q);
  }
  if(t-lastSensor>=340){
    lastSensor=t;
    uint8_t data[18];
    if(addr && getReg(addr,8,data,18)){
      bt.print("I");
      for(int i=0;i<9;i++){bt.print(',');bt.print(int16_t(data[2*i]|(uint16_t(data[2*i+1])<<8)));}
      bt.println();
    }else{bt.println("I,NA");}
  }
  service();
}
