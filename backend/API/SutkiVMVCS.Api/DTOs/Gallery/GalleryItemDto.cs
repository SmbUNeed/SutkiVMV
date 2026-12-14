namespace SutkiVMVCS.DTOs.Gallery;

public class GalleryItemDto
{
    public int Id { get; set; }
    public string ImagePath { get; set; } = "";
    public bool IsMain { get; set; }
}