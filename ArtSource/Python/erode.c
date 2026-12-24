#include <math.h>
#include <stdlib.h>
// droplet hydraulic erosion (after H. T. Beyer) on an N*N float heightmap in metres
static unsigned s_=1; static float rnd(){ s_=s_*1664525u+1013904223u; return (s_>>8)/16777216.f; }
void erode(float*h,const float*mask,int N,int drops,int seed){ s_=seed; int R=3; float B[49]; int bi=0; float bs=0; for(int y=-R;y<=R;y++)for(int x=-R;x<=R;x++){ float d=sqrtf(x*x+y*y); float w=d<R?(R-d):0; B[bi++]=w; bs+=w; } for(int i=0;i<49;i++)B[i]/=bs;
 for(int k=0;k<drops;k++){ float px=4+rnd()*(N-9),py=4+rnd()*(N-9),dx=0,dy=0,v=1,w=1,s=0; if(mask[(int)py*N+(int)px]<0.02f) continue;
  for(int l=0;l<64;l++){ int ix=(int)px,iy=(int)py; float u=px-ix,t=py-iy; int i=iy*N+ix; float a=h[i],b=h[i+1],c=h[i+N],d=h[i+N+1]; float gx=(b-a)*(1-t)+(d-c)*t,gy=(c-a)*(1-u)+(d-b)*u; float h0=a*(1-u)*(1-t)+b*u*(1-t)+c*(1-u)*t+d*u*t; dx=dx*.06f-gx*.94f; dy=dy*.06f-gy*.94f; float q=sqrtf(dx*dx+dy*dy); if(q<1e-6f)break; dx/=q;dy/=q; float nx=px+dx,ny=py+dy; if(nx<4||ny<4||nx>=N-5||ny>=N-5)break; int jx=(int)nx,jy=(int)ny; float uu=nx-jx,tt=ny-jy; int j=jy*N+jx; float h1=h[j]*(1-uu)*(1-tt)+h[j+1]*uu*(1-tt)+h[j+N]*(1-uu)*tt+h[j+N+1]*uu*tt; float dh=h1-h0; float cap=fmaxf(-dh,.01f)*v*w*5.f; float m=mask[i];
   if(s>cap||dh>0){ float dep=dh>0?fminf(dh,s):(s-cap)*.30f; s-=dep; dep*=m; h[i]+=dep*(1-u)*(1-t);h[i+1]+=dep*u*(1-t);h[i+N]+=dep*(1-u)*t;h[i+N+1]+=dep*u*t; }
   else { float er=fminf((cap-s)*.28f,-dh); for(int y=-R,z=0;y<=R;y++)for(int x=-R;x<=R;x++,z++){ h[i+y*N+x]-=er*B[z]*m; } s+=er; }
   v=sqrtf(fmaxf(v*v-dh*4.f,0.01f)); if(v>8)v=8; w*=.985f; px=nx;py=ny; if(h1<-6)break; } } }
