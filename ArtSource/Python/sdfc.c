// SDF evaluator + toon software rasterizer used by the Lumenfall art pipeline.
#include <math.h>
#include <stdlib.h>
#include <string.h>
#include <float.h>
typedef struct { float x,y,z; } v3;
static inline float dot3(const float*a,const float*b){return a[0]*b[0]+a[1]*b[1]+a[2]*b[2];}
static inline float clampf(float x,float a,float b){return x<a?a:(x>b?b:x);}
static inline float smin(float a,float b,float k){ if(k<=1e-6f) return a<b?a:b; float h=fmaxf(k-fabsf(a-b),0.f)/k; return fminf(a,b)-h*h*k*0.25f; }
static inline float smax(float a,float b,float k){ return -smin(-a,-b,k); }
// round cone (iq)
static inline float roundcone(const float*p,const float*a,const float*b,float r1,float r2){
  float ba[3]={b[0]-a[0],b[1]-a[1],b[2]-a[2]}; float l2=dot3(ba,ba); float rr=r1-r2; float a2=l2-rr*rr; float il2=1.f/l2;
  float pa[3]={p[0]-a[0],p[1]-a[1],p[2]-a[2]}; float y=dot3(pa,ba); float z=y-l2;
  float t[3]={pa[0]*l2-ba[0]*y,pa[1]*l2-ba[1]*y,pa[2]*l2-ba[2]*y}; float x2=dot3(t,t); float y2=y*y*l2, z2=z*z*l2;
  float k=(rr>0?1.f:(rr<0?-1.f:0.f))*rr*rr*x2;
  if((z>0?1.f:-1.f)*a2*z2>k) return sqrtf(x2+z2)*il2-r2;
  if((y>0?1.f:-1.f)*a2*y2<k) return sqrtf(x2+y2)*il2-r1;
  return (sqrtf(x2*a2*il2)+y*rr)*il2-r1;
}
// prim layout: 20 floats: type, op, k, mirror, params[16]
// type0 roundcone a3 b3 r1 r2 ; type1 ellipsoid c3 r3 rot9(row major world->local) ; type2 rounded box c3 h3 rot9 round
void sdf_eval(const float*P,int n,const float*prims,int np,float*out){
  #pragma omp parallel for schedule(static)
  for(int i=0;i<n;i++){
    float d=1e3f; float px=P[3*i],py=P[3*i+1],pz=P[3*i+2];
    for(int j=0;j<np;j++){
      const float*q=prims+24*j; int type=(int)q[0],op=(int)q[1]; float k=q[2]; int mir=(int)q[3]; const float*a=q+4;
      float p[3]={mir?fabsf(px):px,py,pz}; float e;
      if(type==0) e=roundcone(p,a,a+3,a[6],a[7]);
      else { float l[3]={p[0]-a[0],p[1]-a[1],p[2]-a[2]}; const float*R=a+6; float m[3]={dot3(R,l),dot3(R+3,l),dot3(R+6,l)};
        if(type==1){ float u[3]={m[0]/a[3],m[1]/a[4],m[2]/a[5]}; float w[3]={u[0]/a[3],u[1]/a[4],u[2]/a[5]}; float k0=sqrtf(dot3(u,u)),k1=sqrtf(dot3(w,w)); e=k1>1e-9f?k0*(k0-1.f)/k1:-fminf(a[3],fminf(a[4],a[5])); }
        else { float r=a[15]; float x=fabsf(m[0])-a[3]+r,y=fabsf(m[1])-a[4]+r,z=fabsf(m[2])-a[5]+r; float ox=fmaxf(x,0),oy=fmaxf(y,0),oz=fmaxf(z,0); e=sqrtf(ox*ox+oy*oy+oz*oz)+fminf(fmaxf(x,fmaxf(y,z)),0.f)-r; }
      }
      if(op==0) d=smin(d,e,k); else if(op==1) d=smax(d,-e,k); else d=smax(d,e,k);
    }
    out[i]=d;
  }
}
// ---------------- rasterizer -----------------
typedef struct { int type; float col[3]; float shade1[3]; float shade2[3]; float spec; float rim; float emis; int tex; int cull; float alpha; float pad[8]; } Mat;
static float* zb; 
static inline void samp(const unsigned char*T,int w,int h,float u,float v,float*o){ u-=floorf(u); v-=floorf(v); v=1.f-v; float fx=u*w-0.5f,fy=v*h-0.5f; int x0=(int)floorf(fx),y0=(int)floorf(fy); float ax=fx-x0,ay=fy-y0; int x1=x0+1,y1=y0+1; x0=(x0+w)%w;x1=(x1+w)%w; y0=y0<0?0:(y0>=h?h-1:y0); y1=y1<0?0:(y1>=h?h-1:y1);
  const unsigned char*a=T+4*(y0*w+x0),*b=T+4*(y0*w+x1),*c=T+4*(y1*w+x0),*d=T+4*(y1*w+x1); for(int i=0;i<4;i++) o[i]=((a[i]*(1-ax)+b[i]*ax)*(1-ay)+(c[i]*(1-ax)+d[i]*ax)*ay)/255.f; }
static inline float ss(float a,float b,float x){ float t=clampf((x-a)/(b-a),0,1); return t*t*(3-2*t); }
static inline float s2l(float c){ return c<=0.04045f?c/12.92f:powf((c+0.055f)/1.055f,2.4f); }
static inline float l2s(float c){ c=clampf(c,0,1); return c<=0.0031308f?c*12.92f:1.055f*powf(c,1.f/2.4f)-0.055f; }
// view: 3x4 world->camera rows (right, up, back) ; f = focal in pixels; persp
void raster(int W,int H,float*rgb,float*depth,const float*V,int nv,const float*N,const float*UV,const float*AO,const int*F,int nf,const int*FM,const Mat*M,int nm,
  const unsigned char**TX,const int*TW,const int*TH,const float*view,float focal,const float*L,const float*lightcol,const float*amb,int pass,float outline,int ortho){
  // pass 0 color, pass 1 outline (inverted hull)
  float*S=(float*)malloc(sizeof(float)*4*nv); const float cam[3]={-(view[0]*view[3]+view[4]*view[7]+view[8]*view[11]),-(view[1]*view[3]+view[5]*view[7]+view[9]*view[11]),-(view[2]*view[3]+view[6]*view[7]+view[10]*view[11])};
  #pragma omp parallel for
  for(int i=0;i<nv;i++){ float p[3]={V[3*i],V[3*i+1],V[3*i+2]};
    float zc=-(dot3(view+8,p)+view[11]); 
    if(pass==1){ float w=outline*AO[4*i+1]*(ortho?1.f:clampf(zc*0.55f,0.25f,2.5f)); p[0]+=N[3*i]*w;p[1]+=N[3*i+1]*w;p[2]+=N[3*i+2]*w; zc=-(dot3(view+8,p)+view[11]); }
    float xc=dot3(view,p)+view[3], yc=dot3(view+4,p)+view[7]; float iz=ortho?1.f:1.f/fmaxf(zc,1e-4f);
    S[4*i]=W*0.5f+xc*focal*iz; S[4*i+1]=H*0.5f-yc*focal*iz; S[4*i+2]=zc; S[4*i+3]=iz; }
  for(int t=0;t<nf;t++){ int a=F[3*t],b=F[3*t+1],c=F[3*t+2]; const Mat*m=M+FM[t]; if(pass==1&&m->cull==3) continue;
    float*A=S+4*a,*B=S+4*b,*C=S+4*c; if(A[2]<0.02f||B[2]<0.02f||C[2]<0.02f) continue;
    float area=(B[0]-A[0])*(C[1]-A[1])-(C[0]-A[0])*(B[1]-A[1]); if(fabsf(area)<1e-9f) continue; int front=area<0; // y-down screen, ccw front
    if(pass==1){ if(front) continue; } else if(m->cull==1&&!front) continue;
    int x0=(int)floorf(fminf(A[0],fminf(B[0],C[0]))),x1=(int)ceilf(fmaxf(A[0],fmaxf(B[0],C[0]))),y0=(int)floorf(fminf(A[1],fminf(B[1],C[1]))),y1=(int)ceilf(fmaxf(A[1],fmaxf(B[1],C[1])));
    if(x0<0)x0=0; if(y0<0)y0=0; if(x1>=W)x1=W-1; if(y1>=H)y1=H-1; float ia=1.f/area;
    for(int y=y0;y<=y1;y++) for(int x=x0;x<=x1;x++){ float px=x+0.5f,py=y+0.5f;
      float w0=((B[0]-px)*(C[1]-py)-(C[0]-px)*(B[1]-py))*ia,w1=((C[0]-px)*(A[1]-py)-(A[0]-px)*(C[1]-py))*ia,w2=1.f-w0-w1; if(w0<0||w1<0||w2<0) continue;
      float iz=w0*A[3]+w1*B[3]+w2*C[3]; float z=ortho?(w0*A[2]+w1*B[2]+w2*C[2]):1.f/iz; float zz=z-m->pad[0]; int id=y*W+x; if(zz>=depth[id]) continue;
      float p0=w0*A[3]/iz,p1=w1*B[3]/iz,p2=w2*C[3]/iz; if(ortho){p0=w0;p1=w1;p2=w2;}
      float col[4]={1,1,1,1}; if(m->tex>=0){ float u=p0*UV[2*a]+p1*UV[2*b]+p2*UV[2*c],v=p0*UV[2*a+1]+p1*UV[2*b+1]+p2*UV[2*c+1]; samp(TX[m->tex],TW[m->tex],TH[m->tex],u,v,col); }
      if(col[3]<0.4f) continue; float alb[3]; for(int k=0;k<3;k++) alb[k]=s2l(col[k])*m->col[k];
      float o[3];
      if(pass==1){ for(int k=0;k<3;k++) o[k]=alb[k]*alb[k]*0.35f+alb[k]*0.06f; if(m->type==3) for(int k=0;k<3;k++) o[k]=alb[k]*0.25f; if(m->type==1){o[0]=alb[0]*0.33f;o[1]=alb[1]*0.13f;o[2]=alb[2]*0.13f;} }
      else {
        float n[3]={p0*N[3*a]+p1*N[3*b]+p2*N[3*c],p0*N[3*a+1]+p1*N[3*b+1]+p2*N[3*c+1],p0*N[3*a+2]+p1*N[3*b+2]+p2*N[3*c+2]}; float il=1.f/sqrtf(dot3(n,n)+1e-12f); n[0]*=il;n[1]*=il;n[2]*=il; if(!front){n[0]=-n[0];n[1]=-n[1];n[2]=-n[2];}
        float wp[3]={p0*V[3*a]+p1*V[3*b]+p2*V[3*c],p0*V[3*a+1]+p1*V[3*b+1]+p2*V[3*c+1],p0*V[3*a+2]+p1*V[3*b+2]+p2*V[3*c+2]};
        float vd[3]={cam[0]-wp[0],cam[1]-wp[1],cam[2]-wp[2]}; if(ortho){vd[0]=view[8];vd[1]=view[9];vd[2]=view[10];} float vl=1.f/sqrtf(dot3(vd,vd)+1e-12f); vd[0]*=vl;vd[1]*=vl;vd[2]*=vl;
        float ao=p0*AO[4*a]+p1*AO[4*b]+p2*AO[4*c]; float nl=dot3(n,L)*0.5f+0.5f; float nv_=clampf(dot3(n,vd),0,1); float nx=dot3(n,view),ny=dot3(n,view+4);
        if(m->type==5){ for(int k=0;k<3;k++) o[k]=alb[k]*(1.f+m->emis); }
        else {
          float s=nl+(ao-1.f)*0.55f; float s1=ss(0.47f,0.53f,s), s2_=ss(0.20f,0.34f,s); if(m->type==1){ s1=ss(0.40f,0.50f,s); s2_=ss(0.1f,0.3f,s);} 
          for(int k=0;k<3;k++){ float sh=alb[k]*(m->shade2[k]+(m->shade1[k]-m->shade2[k])*s2_); float li=lightcol[k]; o[k]=(sh+(alb[k]-sh)*s1)*(amb[k]+(li-amb[k])*(0.55f+0.45f*s1)); }
          float h[3]={L[0]+vd[0],L[1]+vd[1],L[2]+vd[2]}; float hl=1.f/sqrtf(dot3(h,h)+1e-12f); float nh=clampf((n[0]*h[0]+n[1]*h[1]+n[2]*h[2])*hl,0,1);
          if(m->type==2){ // metal : matcap-like bands
            float r=ny*0.62f+nx*-0.28f; float b1=ss(0.05f,0.35f,r), b2=ss(-0.55f,-0.30f,r)*(1-ss(-0.30f,-0.12f,r)); float hi=ss(0.55f,0.62f,r)*(1-ss(0.78f,0.84f,r)); for(int k=0;k<3;k++){ float dk=alb[k]*alb[k]*0.55f; float v=dk+(alb[k]-dk)*(0.25f+0.75f*b1)+alb[k]*b2*0.35f; v+= hi*(0.55f*alb[k]+0.45f); v+=powf(nh,60.f)*1.2f; o[k]=v*(amb[k]+(lightcol[k]-amb[k])*(0.6f+0.4f*s1))*(0.55f+0.45f*ao);} }
          else if(m->type==3){ // hair ring
            float u=m->tex>=0?col[3]:1; (void)u; float band=ny+ (nv_-0.9f)*0.12f; float ring=ss(0.30f,0.40f,band)*(1-ss(0.52f,0.60f,band)); float st=0.5f+0.5f*sinf((p0*UV[2*a]+p1*UV[2*b]+p2*UV[2*c])*38.f); ring*=0.45f+0.55f*st; for(int k=0;k<3;k++) o[k]+=ring*(0.30f*alb[k]+0.16f)*m->spec*(0.45f+0.55f*s1)*ao; }
          else if(m->type==4){ float g=powf(nh,30.f); float f=powf(1-nv_,2.f); for(int k=0;k<3;k++) o[k]=alb[k]*(0.45f+0.8f*ss(0.3f,0.8f,ny*0.5f+0.5f))+g*1.0f+f*0.35f*alb[k]+ss(0.6f,0.7f,-nx*0.5f-ny*0.4f+0.3f)*alb[k]*0.8f; }
          else { float g=ss(0.72f,0.98f,powf(nh,16.f))*m->spec; for(int k=0;k<3;k++) o[k]+=g*(0.55f*alb[k]+0.035f)*s1; }
          float fr=ss(0.62f,0.80f,1-nv_)*ss(0.35f,0.65f,nl)*m->rim*ao; for(int k=0;k<3;k++) o[k]+=fr*(0.35f*alb[k]+0.10f)*lightcol[k];
          for(int k=0;k<3;k++) o[k]+=alb[k]*m->emis;
        } }
      depth[id]=zz; rgb[3*id]=o[0]; rgb[3*id+1]=o[1]; rgb[3*id+2]=o[2]; } }
  free(S);
}
void tonemap(float*rgb,int n,unsigned char*out){ for(int i=0;i<n*3;i++){ float c=rgb[i]; c=c<0?0:c; float a=0.80f; if(c>a) c=a+(1-a)*(1-expf(-(c-a)/(1-a))); out[i]=(unsigned char)(l2s(c)*255.f+0.5f);} }
