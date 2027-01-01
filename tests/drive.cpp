#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <assert.h>
#define PB12 12
#define PB0 0
#define PB1 1
#define HIGH 1
#define LOW 0
#define PERCENT_COMPARE_FORMAT 0
#define MICROSEC_COMPARE_FORMAT 1
#define min(a,b) ((a)<(b)?(a):(b))
uint32_t tick=0;
uint32_t millis(){return tick;}
int pins[16];
void digitalWrite(int p,int v){pins[p]=v;}
struct PWM { int v[3];void setCaptureCompare(int i,int n,int){v[i]=n;} } motor,servo;
struct BT { const char *ptr="";int available(){return *ptr;} char read(){return *ptr++;}}bt;
#include "drive_logic.hpp"
void send(const char *p,int t){
 tick=lastQuery=t;noteQuery(t);bt.ptr=p;service();assert(!motor.v[1]||!motor.v[2]);
}
void basic(){
 char f[5][80];FILE *file=fopen("work/frames.txt","r");assert(file);
 for(int i=0;i<5;i++)assert(fgets(f[i],80,file));
 lockDrive();send(f[1],1085);assert(!armed&&!pins[12]);
 send(f[0],1000);assert(armed&&!pins[12]);
 send(f[1],1085);assert(actual==4&&pins[12]&&motor.v[2]==4&&servo.v[1]==1200);
 send(f[2],1170);assert(!pins[12]&&actual==0&&servo.v[1]==1500);
 send(f[3],1255);assert(armed&&!pins[12]);
 tick=1700;service();assert(!armed&&!pins[12]&&!servo.v[1]);
 tick=1000;previousSign=0;send(f[0],1000);send(f[1],1085);tick=1384;service();assert(armed);tick=1385;service();assert(!armed&&!pins[12]);
 previousSign=0;send(f[0],1000);send(f[1],1085);send("!",1090);assert(!armed&&!pins[12]);
 previousSign=0;send(f[0],1000);send(f[3],1255);assert(actual==-4&&motor.v[1]==4&&servo.v[1]==1800);
 send("D,1260,40,0*XX\n",1260);assert(!armed&&!pins[12]);
 puts("PASS locked start, forward, servo, release, reverse interlock, timeout 300 ms, STOP, reverse, bad frame");
}
void latency(unsigned lag){
  lockDrive();previousSign=0;armed=true;lastRx=1000;
  unsigned next=1000;
  for(unsigned n=0;n<40;n++){
    unsigned tag=1000+n*85;
    tick=tag+lag;
    while(next<=tick){noteQuery(next);next+=85;}
    char p[48],line[60];snprintf(p,48,"D,%u,12,0",tag);
    snprintf(line,60,"%s*%02X\n",p,check(p));bt.ptr=line;service();
    assert(armed&&lastRx==tick&&pins[12]);
  }
  tick+=300;service();assert(!armed&&!pins[12]);
  printf("PASS %u ms, 40 frames + disconnect\n",lag);
}
int main(){
 lockDrive();
 for(int angle=-50;angle<=50;angle+=2){
   drive(0,angle);assert(!pins[12]&&servo.v[1]==1500-angle*10);
   assert(servo.v[1]>=1000&&servo.v[1]<=2000);
 }
 puts("PASS 51 steering positions with disabled motor");
 basic();latency(70);latency(85);latency(90);latency(110);latency(150);latency(200);
 lockDrive();noteQuery(1000);noteQuery(1085);noteQuery(1170);
 assert(acceptReply(1085,1180));assert(!acceptReply(1000,1180));assert(!acceptReply(1085,1181));assert(acceptReply(1170,1181));
 noteQuery(2000);assert(!acceptReply(2000,2201));noteQuery(2300);lockDrive();assert(!acceptReply(2300,2350));
 noteQuery(0xfffffff0);assert(acceptReply(0xfffffff0,74));
 puts("PASS old, duplicate, expired, stop, clock rollover");
}
