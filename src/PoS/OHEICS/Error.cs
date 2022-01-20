namespace PoS.OHEICS
{
    public class Error
    {
        public Exceptiondetail ExceptionDetail { get; set; }
        public string ExceptionType { get; set; }
        public string Message { get; set; }
        public string StackTrace { get; set; }
    }

    public class Exceptiondetail
    {
        public object HelpLink { get; set; }
        public Innerexception InnerException { get; set; }
        public string Message { get; set; }
        public string StackTrace { get; set; }
        public string Type { get; set; }
    }

    public class Innerexception
    {
        public object HelpLink { get; set; }
        public Innerexception1 InnerException { get; set; }
        public string Message { get; set; }
        public string StackTrace { get; set; }
        public string Type { get; set; }
    }

    public class Innerexception1
    {
        public object HelpLink { get; set; }
        public object InnerException { get; set; }
        public string Message { get; set; }
        public string StackTrace { get; set; }
        public string Type { get; set; }
    }
}
