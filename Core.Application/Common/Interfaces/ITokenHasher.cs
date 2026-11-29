namespace Core.Application.Common.Interfaces;

public interface ITokenHasher
{
    string Hash(string token);
}
