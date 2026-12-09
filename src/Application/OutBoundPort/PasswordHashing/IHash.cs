namespace Application.OutBoundPort.PasswordHashing
{
    public interface IHash
    {
        string Hash(string password);
    }
}
