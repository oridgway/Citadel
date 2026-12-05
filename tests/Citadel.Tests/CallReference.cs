namespace Citadel.Tests;

internal static class CallReference
{
    public static string Create(string name)
    {
        string code;
        switch (name)
        {
            case "Direct":
                code = "int Work(int n,int a,int b){if(n<=0)return a;return Work(n-1,a+n,b);}int Entry(int n,int a,int b){return Work(n,a,b);}"; break;
            case "Mutual":
                code = "int Leaf(int,int,int);int Work(int n,int a,int b){if(n<=0)return a;return Leaf(n-1,a+1,b);}int Leaf(int n,int a,int b){if(n<=0)return a;return Work(n-1,a+2,b);}int Entry(int n,int a,int b){return Work(n,a,b);}"; break;
            case "Nested":
                code = "int Leaf(int a,int b,int c){return a-b+c*3;}int Work(int a,int b,int c){return Leaf(b,a,c);}int Entry(int a,int b,int c){return Work(a,b,c);}"; break;
            case "Void":
                code = "void Work(int a){int t=a*3;(void)t;}int Entry(int a,int b,int c){Work(a);return a-b+c;}"; break;
            case "Mixed":
                code = "double Work(int a,long long b,float c,double d){return (d-(double)c)+(double)(int)b+(double)a;}double Entry(int a,long long b,float c,double d){return Work(a,b,c,d);}"; break;
            case "Single":
                code = "float Work(float a,float b){return a-b;}float Entry(float a,float b){return Work(a,b);}"; break;
            case "Wide":
                code = "long long Work(long long a,long long b){return a-b;}long long Entry(long long a,long long b){return Work(a,b);}"; break;
            case "Narrow":
                code = "short Work(signed char a,unsigned char b,short c,unsigned short d){return (short)(a-b+c-d);}short Entry(signed char a,unsigned char b,short c,unsigned short d){return Work(a,b,c,d);}"; break;
            case "Boolean":
                code = "_Bool Work(_Bool a,_Bool b){return a==b;}_Bool Entry(_Bool a,_Bool b){return Work(a,b);}"; break;
            case "Zero":
                code = "int Work(void){return -17;}int Entry(void){return Work();}"; break;
            default:
                code = "int Work(int a,int b,int c){return a-b+c*3;}int Entry(int a,int b,int c){return Work(a,b,c);}"; break;
        }

        // Prefix only complete identifier tokens, preserving C argument names.
        return System.Text.RegularExpressions.Regex.Replace(code, @"\b(Entry|Work|Leaf)\b", match => name + "_" + match.Value);
    }
}
