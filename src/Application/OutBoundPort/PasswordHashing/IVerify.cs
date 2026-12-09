namespace Application.OutBoundPort.PasswordHashing
{
    public interface IVerify
    {
        bool Verify(string passwordHash, string password);
    }
}
