namespace Application.OutBoundPort.IPasswordHash
{
    public interface IHash
    {
        string Hash(string password);
    }
}
