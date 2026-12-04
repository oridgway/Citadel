namespace Citadel.Tests;

internal static class TransportReference
{
    public static string Synthetic(string name)
    {
        string type = name.EndsWith("I64", StringComparison.Ordinal) ? "long long" : name.EndsWith("Single", StringComparison.Ordinal) ? "float" : name.EndsWith("Double", StringComparison.Ordinal) ? "double" : "int";
        if (name.StartsWith("Identity", StringComparison.Ordinal))
        {
            return type + " Reference(" + type + " a) { return a; }";
        }
        if (name.StartsWith("Select", StringComparison.Ordinal))
        {
            return type + " Reference(int c," + type + " a," + type + " b) { return c?a:b; }";
        }
        if (name.StartsWith("Beneath", StringComparison.Ordinal))
        {
            string condition = name.Contains("Compare", StringComparison.Ordinal) ? "a>b" : name.Contains("True", StringComparison.Ordinal) ? "c!=0" : "c==0";
            return "int Reference(int a,int b,int c) { return (" + condition + ")?a-b:b-a; }";
        }
        if (name.StartsWith("Mixed", StringComparison.Ordinal))
        {
            if (name == "MixedLoop")
            {
                return "int Reference(int a,long long b,float c,double d,int n) { do { ++a; --n; } while(n>0); return a; }";
            }

            string selected = name == "MixedI32" ? "a" : name == "MixedI64" ? "b" : name == "MixedSingle" ? "c" : "d";
            return type + " Reference(int a,long long b,float c,double d) { return " + selected + "; }";
        }
        if (name.StartsWith("Snapshot", StringComparison.Ordinal))
        {
            return "int Reference(int a,int b) { return a-b; }";
        }
        if (name.StartsWith("LoopSwap", StringComparison.Ordinal))
        {
            return type + " Reference(" + type + " a," + type + " b,int n) { do { " + type + " t=a; a=b; b=t; --n; } while(n>0); return " + (type == "int" ? "a-b" : "a") + "; }";
        }

        switch (name)
        {
            case "Identical": return "int Reference(int a,int c) { return a; }";
            case "Order": return "int Reference(int a,int b) { return a-b; }";
            case "Duplicate": return "int Reference(int a,int b) { return a+a-b; }";
            case "ThreeWay": return "int Reference(int c,int a,int b,int d) { return c<0?a:c==0?b:d; }";
            case "LoopAccumulator": return "int Reference(int a,int n) { for(int i=n;i>0;--i) a+=i; return a; }";
            case "Nested": return "int Reference(int a,int outer,int inner) { for(int i=0;i<outer;i++) for(int j=0;j<inner;j++) ++a; return a; }";
            case "MultipleEntry": return "int Reference(int a,int c,int n) { int v=c?2:1; do { a+=v; v=3-v; --n; } while(n>0); return a; }";
            case "Spin": return "int Reference(int a) { for(;;) { } }";
            default: throw new ArgumentException("Unknown transport fixture.", nameof(name));
        }
    }

    public static string Roslyn(string name)
    {
        switch (name)
        {
            case "SelectAndAdd": return "int Reference(_Bool c,int a,int b) { return (c?a:b)+10; }";
            case "Nested": return "int Reference(int c,int inner,int a,int b) { return 10+(c>0?(inner>0?a:b):b); }";
            case "MixedOperands": return "int Reference(int a,int c,int b) { return a-(c>0?b:c); }";
            case "SelectSingle": return "float Reference(_Bool c,float a,float b) { return c?a:b; }";
            case "SelectDouble": return "double Reference(_Bool c,double a,double b) { return c?a:b; }";
            case "LocalSnapshot": return "int Reference(int a,int b,_Bool c) { int original=a; a=c?a:b; return original-a; }";
            case "ArgumentAssignment": return "int Reference(int a,int b,_Bool c) { a=(c?a:b)+1; return a-b; }";
            default: throw new ArgumentException("Unknown Roslyn transport fixture.", nameof(name));
        }
    }
}
