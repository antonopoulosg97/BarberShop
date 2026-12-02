namespace BarberShop.Exceptions
{
    public class ConflictException : AppException
    {
        private static readonly string DEFAULT_CODE = "Conflict";

        public ConflictException(string code, string message) : base(code + DEFAULT_CODE, message)
        {
        }
    }
}
