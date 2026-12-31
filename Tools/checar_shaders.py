# Compila o HLSL dos shaders com glslangValidator (pacote glslang-tools), com o Unity imitado.
import re,subprocess,sys
import os
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Assets','Resources','')
pre='''
#define fixed float
#define fixed3 float3
#define fixed4 float4
#define half float
#define half3 float3
#define half4 float4
#define INTERNAL_DATA float3 tSpace0; float3 tSpace1; float3 tSpace2;
#define WorldNormalVector(d,n) float3(dot(d.tSpace0,n), dot(d.tSpace1,n), dot(d.tSpace2,n))
#define UNITY_INITIALIZE_OUTPUT(t,o) o = (t)0;
sampler2D dummy_;
struct appdata_full { float4 vertex : POSITION; float3 normal : NORMAL; float4 tangent : TANGENT; };
struct appdata_img { float4 vertex : POSITION; float2 texcoord : TEXCOORD0; };
float4 _Time; float3 _WorldSpaceCameraPos; float4x4 unity_ObjectToWorld; float4x4 unity_CameraProjection; float4 _ProjectionParams;
void DecodeDepthNormal(float4 e, out float d, out float3 n) { d = e.x; n = e.yzw; }
#define UNITY_UV_STARTS_AT_TOP 1
struct v2f_img { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
struct SurfaceOutputStandard { float3 Albedo; float3 Normal; float3 Emission; float Metallic; float Smoothness; float Occlusion; float Alpha; };
float4 UnityObjectToClipPos(float4 v) { return v; }
'''
def run(name, code, stage, entry):
    os.makedirs('/tmp/sh', exist_ok=True); p=f'/tmp/sh/{name}.hlsl'; open(p,'w').write(code)
    r=subprocess.run(['glslangValidator','-D','-V','--amb','--aml','-S',stage,'-e',entry,p,'-o','/tmp/sh/o.spv'],capture_output=True,text=True)
    print(name,entry,'OK' if r.returncode==0 else 'ERRO\n'+r.stdout)
def body(s):
    s=re.sub(r'^\s*#(pragma|include).*$','',s,flags=re.M); return s
flat=open(R+'Flat.shader').read()
b=body(flat.split('CGPROGRAM')[1].split('ENDCG')[0])
run('flat', pre+b+"float4 main_(Input i) : SV_Target { SurfaceOutputStandard o = (SurfaceOutputStandard)0; surf(i,o); return float4(o.Albedo+o.Emission+o.Normal,1); }", 'frag','main_')
run('flat_v', pre+b+"float4 main_(appdata_full a) : SV_Position { Input i; vert(a,i); return i.objPos; }", 'vert','main_')
post=open(R+'Post.shader').read()
inc=body(post.split('CGINCLUDE')[1].split('ENDCG')[0])
run('post_vert', pre+inc, 'vert', 'vert')
for e in ['bright','soften','combine','occlusion','volume','fxaa']: run('post_'+e, pre+inc, 'frag', e)
for n in ['Beam','Sky','Shaft']:
    c=body(open(R+n+'.shader').read().split('CGPROGRAM')[1].split('ENDCG')[0])
    run(n+'_v',pre+c,'vert','vert'); run(n+'_f',pre+c,'frag','frag')
