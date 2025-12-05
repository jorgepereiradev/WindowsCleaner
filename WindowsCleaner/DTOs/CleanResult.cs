namespace WindowsCleaner.DTOs
{
    internal class CleanResult
    {
        public long BytesFreed { get; set; }
        public required string Category { get; set; }
        public int Errors { get; set; }
        public int ItemsRemoved { get; set; }
    }
}