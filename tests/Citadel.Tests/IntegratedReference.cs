using System.Globalization;

namespace Citadel.Tests;

internal static class IntegratedReference
{
    public static string Roslyn(string name)
    {
        switch (name)
        {
            case "IntegerState":
                return "int Reference(int v,int m,int n){unsigned s=(unsigned)v;for(int o=0;o<(n&7);++o){for(int i=0;i<3;++i){switch((m+i)&3){case 0:s=(s<<((unsigned)(m+o)&31))^0xA55A00FFU;break;case 1:s=s*33U+(unsigned)i;break;case 2:if(!(s&1))continue;s>>=((unsigned)(m-i)&31);break;default:s=~s;}}if(!s)return o;}return (int)s;}";
            case "NarrowState":
                return "int Reference(int v,int m,int n){unsigned char s=(unsigned char)v;unsigned short a=(unsigned short)(v>>8);_Bool e=m!=0;for(int i=0;i<(n&7);++i){s=(unsigned char)(s+(e?i:m));a=(unsigned short)(a^((unsigned)s<<((unsigned)m&31)));e=s>127;if(!e&&i>4)break;}return a-s+(e?1:0);}";
            case "SignedWide":
                return "long long Reference(long long v,int m,int n){long long a=v;n&=7;while(n>0){v=(v>>((unsigned)m&63))+((long long)((unsigned long long)a<<((unsigned)n&63)));v^=(long long)(m>0?n:-n);--n;}return v-a;}";
            case "UnsignedWide":
                return "unsigned long long Reference(unsigned long long v,int m,int n){unsigned long long a=v;for(unsigned i=0;i<(unsigned)(n&7);++i){v=(v>>((unsigned)m&63))*17ULL+(a<<(i&63));if(v<a)v^=0x8000000000000001ULL;}return v;}";
            case "ProcessSingle":
                return "float Reference(float v,float g,int m,int n){for(int i=0;i<(n&7);++i){switch(m&3){case 0:v=v*g+0.25f;break;case 1:v=v-g;break;case 2:v=-v;break;default:v=v/g;}if(v< -16.0f)v=-16.0f;else if(v>16.0f)v=16.0f;}return v;}";
            case "ProcessDouble":
                return "double Reference(double v,double g,int m,int n){for(int i=0;i<(n&7);++i){switch(m&3){case 0:v=v*g+0.25;break;case 1:v=v-g;break;case 2:v=-v;break;default:v=v/g;}if(v< -16.0)v=-16.0;else if(v>16.0)v=16.0;}return v;}";
            case "MixedPrecision":
                return "double Reference(float s,double o,int m,int n){double r=o;for(int i=0;i<(n&7);++i){float c=s;s=(float)(r>0.0?r:-r);r=(double)c+(m>0?o:-o);if(m==i)return r;}return r;}";
            case "Saturating":
                return "int Reference(float v,int m,int n){int r;if(v!=v)r=0;else switch(m&3){case 0:r=v<=-2147483648.0f?(-2147483647-1):v>=2147483648.0f?2147483647:(int)v;break;case 1:r=v<=0.0f?0:v>=255.0f?255:(int)v;break;case 2:r=v<=-32768.0f?-32768:v>=32767.0f?32767:(int)v;break;default:r=v<=0.0f?0:v>=4294967296.0f?-1:(int)(unsigned)v;}for(int i=0;i<(n&7);++i)r=(r^m)+i;return r;}";
            case "SelectBitsSingle":
                return "float Reference(float a,float b,int m,int n){for(int i=0;i<(n&7);++i){float c=a;a=(m==0||m==2)?b:a;b=c;}return a;}";
            case "SelectBitsDouble":
                return "double Reference(double a,double b,int m,int n){for(int i=0;i<(n&7);++i){double c=a;a=(m==0||m==2)?b:a;b=c;}return a;}";
            default:
                throw new ArgumentException("Unknown integrated reference.", nameof(name));
        }
    }

    public static string Generated(CompositionProgram program)
    {
        string add = program.Addend.ToString(CultureInfo.InvariantCulture);
        string mask = program.Mask.ToString(CultureInfo.InvariantCulture);
        string factor = program.Factor.ToString(CultureInfo.InvariantCulture);
        string shift = (program.Shift & 31).ToString(CultureInfo.InvariantCulture);
        string threshold = program.Threshold.ToString(CultureInfo.InvariantCulture);
        return "int Reference(int v,int m,int n){int a=v;for(int i=0;i<(n&7);++i){int c=v;a+=(" + add + ");switch((m+i)&7){case 0:v+=(" + add + ");break;case 1:v^=(" + mask + ");break;case 2:v*=(" + factor + ");break;default:v=(int)((unsigned)v<<" + shift + ");}v^=a;v=c<(" + threshold + ")?v^(" + mask + "):v-(" + add + ");}return v;}";
    }
}
