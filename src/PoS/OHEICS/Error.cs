namespace PoS.OHEICS
{
    public class Error
    {
        public Exceptiondetail ExceptionDetail { get; set; } = default!;
		public string ExceptionType { get; set; } = default!;
		public string Message { get; set; } = default!;
		public string StackTrace { get; set; } = default!;
	}

    public class Exceptiondetail
    {
        public object HelpLink { get; set; } = default!;
		public Innerexception InnerException { get; set; } = default!;
		public string Message { get; set; } = default!;
		public string StackTrace { get; set; } = default!;
		public string Type { get; set; } = default!;
	}

    public class Innerexception
    {
        public object HelpLink { get; set; } = default!;
		public Innerexception1 InnerException { get; set; } = default!;
		public string Message { get; set; } = default!;
		public string StackTrace { get; set; } = default!;
		public string Type { get; set; } = default!;
	}

    public class Innerexception1
    {
        public object HelpLink { get; set; } = default!;
		public object InnerException { get; set; } = default!;
		public string Message { get; set; } = default!;
		public string StackTrace { get; set; } = default!;
		public string Type { get; set; } = default!;
	}
}
