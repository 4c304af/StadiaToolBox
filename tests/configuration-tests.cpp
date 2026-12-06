#include "../driver/configuration.h"
#include <stdio.h>
#include <stdlib.h>
static int checks=0;
static void Assert(bool value,const char* text) {checks++;if(!value){printf("FAIL: %s\n",text);exit(1);}}
static int Read16(const uint8_t* b){return b[0]|(b[1]<<8);}
int main() {
    STADIA_CONFIG c;StadiaConfigDefault(&c);Assert(sizeof(c)==64,"ABI size");Assert(StadiaConfigValid(&c),"default accepted");
    uint8_t raw[10]={3,8,0,0,128,128,128,128,0,0},out[16];
    StadiaTranslate(raw,&c,out,0);for(int i=0;i<4;i++)Assert(Read16(out+2*i)==32768,"idle axes centered");Assert(out[12]==0 && out[13]==0 && out[14]==0 && out[15]==0,"idle buttons released");
    raw[3]=64;StadiaTranslate(raw,&c,out,0);Assert(out[13]==1,"default A");c.Map[0]=2;StadiaTranslate(raw,&c,out,0);Assert(out[13]==2,"A to B");c.Map[0]=0;StadiaTranslate(raw,&c,out,0);Assert(out[13]==0,"A disabled");
    raw[3]=0;raw[2]=1;c.Map[11]=1;StadiaTranslate(raw,&c,out,0);Assert(out[13]==1,"capture mapped to A");
    raw[2]=2;c.Map[12]=8;StadiaTranslate(raw,&c,out,0);Assert(out[13]==128,"assistant mapped to Menu");raw[2]=0;StadiaConfigDefault(&c);
    raw[8]=128;raw[9]=64;StadiaTranslate(raw,&c,out,0);Assert(Read16(out+8)==128*1023/255 && Read16(out+10)==64*1023/255,"independent analog triggers");
    c.Map[17]=1;StadiaTranslate(raw,&c,out,0);Assert(Read16(out+8)==0 && (out[13]&1)!=0,"trigger to digital threshold");raw[8]=100;StadiaTranslate(raw,&c,out,0);Assert((out[13]&1)==0,"trigger below threshold");
    StadiaConfigDefault(&c);c.Map[0]=18;raw[3]=64;StadiaTranslate(raw,&c,out,0);Assert(Read16(out+8)==1023,"button to full analog trigger");raw[3]=0;
    c.Flags=32;raw[8]=255;raw[9]=0;StadiaTranslate(raw,&c,out,0);Assert(Read16(out+8)==0 && Read16(out+10)==1023,"swap triggers");
    StadiaConfigDefault(&c);raw[8]=raw[9]=0;raw[1]=1;StadiaTranslate(raw,&c,out,0);Assert(out[12]==2,"diagonal dpad");raw[1]=8;
    c.Map[0]=14;c.Map[1]=15;raw[3]=64|32;StadiaTranslate(raw,&c,out,0);Assert(out[12]==0,"opposite dpad cancellation");raw[3]=0;
    // Exhaustive axis bounds, monotonicity and inversion across the supported
    // settings range, including full deflection and an exact center.
    for(int dz=0;dz<=40;dz++)for(int sens=50;sens<=200;sens++) {
        int previous=0;
        for(int r=0;r<=255;r++) {
            int v=StadiaAxis((uint8_t)r,dz,sens,0,0,0,0),inv=StadiaAxis((uint8_t)r,dz,sens,1,0,0,0);
            Assert(v>=2 && v<=65534,"axis bounds");Assert(v>=previous,"axis monotonic");Assert(v+inv==65536,"axis inversion symmetry");previous=v;
        }
        Assert(StadiaAxis(128,dz,sens,0,0,0,0)==32768,"axis exact center");
    }
    c.LeftSensitivity=0;c.Checksum=StadiaConfigChecksum(&c);Assert(!StadiaConfigValid(&c),"reject zero sensitivity");
    StadiaConfigDefault(&c);c.Map[0]=255;c.Checksum=StadiaConfigChecksum(&c);Assert(!StadiaConfigValid(&c),"reject invalid destination");
    StadiaConfigDefault(&c);c.Checksum^=1;Assert(!StadiaConfigValid(&c),"reject corrupt report");
    for(int gain=0;gain<=200;gain++) {
        int previous=0;
        for(int input=0;input<=255;input++) {
            int value=StadiaMotor((uint8_t)input,(uint8_t)gain);
            Assert(value==(input*gain/100>255?255:input*gain/100),"motor saturation");
            Assert(value>=previous,"motor monotonicity");previous=value;
            if(gain==100)Assert(value==input,"unity gain unchanged");
            if(input==0||gain==0)Assert(value==0,"motor silence preserved");
        }
    }
    StadiaConfigDefault(&c);c.StrongScale=200;c.WeakScale=150;c.Checksum=StadiaConfigChecksum(&c);Assert(StadiaConfigValid(&c),"amplified profile accepted");
    c.StrongScale=201;c.Checksum=StadiaConfigChecksum(&c);Assert(!StadiaConfigValid(&c),"excessive gain rejected");
    // Response curve and smoothing share the same validated report.
    StadiaConfigDefault(&c);
    c.LeftCurve=1;c.Checksum=StadiaConfigChecksum(&c);Assert(StadiaConfigValid(&c),"slow-start curve accepted");
    c.LeftCurve=2;c.Checksum=StadiaConfigChecksum(&c);Assert(StadiaConfigValid(&c),"fast curve accepted");
    c.LeftCurve=3;c.Checksum=StadiaConfigChecksum(&c);Assert(!StadiaConfigValid(&c),"invalid curve rejected");
    c.LeftCurve=0;c.LeftSmooth=1;c.Checksum=StadiaConfigChecksum(&c);Assert(StadiaConfigValid(&c),"light smoothing accepted");
    c.LeftSmooth=2;c.Checksum=StadiaConfigChecksum(&c);Assert(StadiaConfigValid(&c),"medium smoothing accepted");
    c.LeftSmooth=3;c.Checksum=StadiaConfigChecksum(&c);Assert(!StadiaConfigValid(&c),"invalid smoothing rejected");
    StadiaConfigDefault(&c);
    c.RightCurve=1;c.Checksum=StadiaConfigChecksum(&c);Assert(StadiaConfigValid(&c),"right slow curve accepted");
    c.RightCurve=3;c.Checksum=StadiaConfigChecksum(&c);Assert(!StadiaConfigValid(&c),"invalid right curve rejected");
    c.RightCurve=0;c.RightSmooth=2;c.Checksum=StadiaConfigChecksum(&c);Assert(StadiaConfigValid(&c),"right smoothing accepted");
    c.RightSmooth=3;c.Checksum=StadiaConfigChecksum(&c);Assert(!StadiaConfigValid(&c),"invalid right smoothing rejected");
    StadiaConfigDefault(&c);
    for(int curve=0;curve<=2;curve++) {
        int previous=0;
        for(int r=0;r<=255;r++) {
            int v=StadiaAxis((uint8_t)r,0,100,0,curve,0,0);
            Assert(v>=2 && v<=65534,"curve axis bounds");
            Assert(v>=previous,"curve monotonic");
            previous=v;
        }
    }
    {
        int state[4]={0,0,0,0};uint8_t smoothRaw[10]={3,8,0,0,255,128,128,128,0,0},smoothOut[16];
        StadiaConfigDefault(&c);c.LeftSmooth=1;c.Checksum=StadiaConfigChecksum(&c);
        StadiaTranslate(smoothRaw,&c,smoothOut,state);int first=Read16(smoothOut);
        StadiaTranslate(smoothRaw,&c,smoothOut,state);int second=Read16(smoothOut);
        Assert(second>=first && second<=65534,"smoothing ramps toward the target");
    }
    printf("PASS: %d checks against the driver's actual translation code.\n",checks);return 0;
}
