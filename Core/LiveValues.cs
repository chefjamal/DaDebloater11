namespace DaDebloater11;

// Windows keeps some desktop values in memory and reads the saved ones only at sign-in. Changing one of the animation switches also
// makes Windows save all of them from memory, which can quietly take back a tweak that was only saved.
// This says which call tells the running desktop about a value. Null means there is none.
public static class LiveValues
{
    public const string Desk=@"Control Panel\Desktop",Mouse=@"Control Panel\Mouse",Mask="UserPreferencesMask";
    public const uint SetMouse=0x04,SetDrag=0x25,SetArrange=0x83;
    public static uint? Setter(EditKind kind,string path,string name)
    {
        if(kind==EditKind.User) return (path,name) switch
        {
            (Mouse,"MouseSpeed" or "MouseThreshold1" or "MouseThreshold2")=>SetMouse,
            (Desk,"DragFullWindows")=>SetDrag,
            (Desk,"WindowArrangementActive")=>SetArrange,
            _=>null
        };
        // Bit n of the mask belongs to the pair 0x1000+2n, and the second number of each pair sets it.
        if(kind!=EditKind.Bit || path!=Desk || name.Split(':') is not [Mask,var index,var mask] || !int.TryParse(index,out int at) || !int.TryParse(mask,out int bit) ||
            at is <0 or >3 || bit is <1 or >128 || !System.Numerics.BitOperations.IsPow2(bit)) return null;
        return (uint)(0x1001+2*(at*8+System.Numerics.BitOperations.Log2((uint)bit)));
    }
}
