using System.Globalization;

namespace Citadel.Tests;

internal static class SwitchReference
{
    public static string Synthetic(string name)
    {
        string type = name.EndsWith("I64", StringComparison.Ordinal) ? "long long" : name != "Single" && name.EndsWith("Single", StringComparison.Ordinal) ? "float" : name.EndsWith("Double", StringComparison.Ordinal) ? "double" : "int";
        if (name.StartsWith("Mixed", StringComparison.Ordinal))
        {
            string selected = name == "MixedI32" ? "a" : name == "MixedI64" ? "b" : name == "MixedSingle" ? "c" : "d";
            return type + " Reference(int s,int a,long long b,float c,double d) { return " + selected + "; }";
        }

        if (name.StartsWith("Identity", StringComparison.Ordinal))
        {
            return type + " Reference(int s," + type + " a) { return a; }";
        }

        if (name == "Spin")
        {
            return "int Reference(int s,int a) { for (;;) {} }";
        }

        if (name == "Loop" || name == "SelfLoop" || name == "EntryLoop")
        {
            return "int Reference(int s,int a) { while(s>0) { a += " + (name == "EntryLoop" ? "1" : "3") + "; --s; } return a; }";
        }

        List<string> cases = new List<string>();
        for (int index = 0; index < SwitchCases.Count(name); index++)
        {
            int selected = name == "Shared" || name == "DefaultShared" ? index % 3 : index;
            if (name == "DefaultShared" && selected == 2)
            {
                selected = -1;
            }

            cases.Add("case " + index.ToString(CultureInfo.InvariantCulture) + ": return a " + (name == "Join" ? "+" : "^") + " (" + SwitchCases.Constant(selected).ToString(CultureInfo.InvariantCulture) + ");");
        }

        return "int Reference(int s,int a) { switch(s) { " + string.Join(" ", cases) + " default: return a " + (name == "Join" ? "+" : "^") + " (" + SwitchCases.Constant(-1).ToString(CultureInfo.InvariantCulture) + "); } }";
    }

    public static string Roslyn(string name)
    {
        string body;
        switch (name)
        {
            case "Dense": body = "switch(s){case 0:return a+17;case 1:return a^123;case 2:return a-31;case 3:return a*7;case 4:return ~a;case 5:return a&255;case 6:return a|1234;case 7:return a>>3;default:return n;}"; break;
            case "Sparse": body = "if(s==-1000)return a;if(s==100)return ~a;if(s==100000)return n;return a-n;"; break;
            case "Expression": body = "switch(s){case 0:return a;case 1:return n;case 2:return a+n;case 3:return a^n;case 4:return ~a;default:return a-n;}"; break;
            case "Grouped": body = "switch(s){case 0:case 2:case 4:return a;case 1:case 3:case 5:return n;default:return -1;}"; break;
            case "Nested": body = "if((unsigned)s<=2){switch(n&3){case 0:return a;case 1:return ~a;case 2:return a+1;default:return a-1;}}return n;"; break;
            case "SwitchInLoop": body = "for(int i=0;i<(n&7);++i){switch((s+i)&3){case 0:a+=i;break;case 1:a^=i;break;case 2:a*=3;break;default:a=~a;}}return a;"; break;
            case "LoopInCase": body = "if((unsigned)s<=2){for(int i=0;i<(n&7);++i)a+=i;}else a^=n;return a;"; break;
            case "For": body = "for(int i=0;i<(n&7);++i)a+=s;return a;"; break;
            case "While": body = "int r=n&7;while(r>0){a-=s;--r;}return a;"; break;
            case "DoWhile": body = "int r=n&7;do{a+=s;--r;}while(r>0);return a;"; break;
            case "NestedLoops": body = "for(int o=0;o<(n&7);++o)for(int i=0;i<(s&3);++i)a+=o-i;return a;"; break;
            case "BreakContinue": body = "for(int i=0;i<(n&7);++i){if(i==(s&3))continue;if(i==5)break;a=a*3+i;}return a;"; break;
            case "EarlyExit": body = "for(int i=0;i<(n&7);++i){if(i==(s&3))return a-i;a+=s;}return a;"; break;
            case "UnsignedLoop": body = "unsigned r=(unsigned)(n&7);for(unsigned i=0;i<r&&i<(unsigned)s;++i){a^=s;}switch((unsigned)s){case 0:return a+1;case 1:return a-1;case 2:return ~a;case 4294967295U:return a^n;default:return a;}"; break;
            case "MutableCounter": body = "n&=7;while(n>0){a+=s;--n;}return a;"; break;
            case "ConditionalSwitch": body = "int r;switch(s){case 0:r=a;break;case 1:r=n;break;case 2:r=~a;break;case 3:r=-n;break;default:r=s>0?a:n;}return 10+r;"; break;
            default: throw new ArgumentException("Unknown reference.", nameof(name));
        }

        return "int Reference(int s,int a,int n) { " + body + " }";
    }
}
