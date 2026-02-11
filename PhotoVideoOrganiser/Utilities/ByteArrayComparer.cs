namespace PhotoVideoOrganiser.Utilities;

public class ByteArrayComparer : IEqualityComparer<byte[]>
{
    public bool Equals(byte[]? x, byte[]? y)
    {
        if (x is null && y is null)
            return true;

        if (x is null || y is null)
            return false;

        return x.SequenceEqual(y);
    }

    public int GetHashCode(byte[] obj)
    {
        unchecked
        {
            int hash = 17;
            foreach (byte b in obj)
                hash = hash * 31 + b;
            return hash;
        }
    }
}

