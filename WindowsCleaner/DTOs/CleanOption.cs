namespace WindowsCleaner.DTOs
{
    internal class CleanOption
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public required string Path { get; set; }
        public bool IsSelected { get; set; } = true;
        public bool IsSystem { get; set; } = false;
    }
}
