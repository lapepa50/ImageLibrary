using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ImageLibrary.Pages;

[ValidateAntiForgeryToken]
public class IndexModel : PageModel
{
    private const long MaximumFileSize = 2097152; // 2 MB max upload size

    private static readonly string[] AllowedExtensions = [".jpg", ".png"]; // list of allowed image file extensions

    private readonly IWebHostEnvironment _environment; // gets the web root path for saving uploaded images

    public IndexModel(IWebHostEnvironment environment) // constructor that takes in the web host environment
    {
        _environment = environment;
    }

    private string MetadataPath =>
    Path.Combine(_environment.ContentRootPath, "data", "images.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    [BindProperty]
    public IFormFile? ImageFile { get; set; } // property to bind the uploaded image file from the form

    public List<ImageItem> Images { get; private set; } = []; // list of uploaded images to display on the page

    public string? UploadError { get; private set; } // property to hold any error messages related to image upload

    public void OnGet() // method that runs when the page is accessed via a GET request
    {
        LoadImages();
    }

    public async Task<IActionResult> OnPostAsync() // method that runs when the form is submitted via a POST request
    {
        LoadImages(); // loads the list of images to display on the page

        if (ImageFile is null || ImageFile.Length == 0) // checks if an image file was uploaded and returns an error depending on the result
        {
            UploadError = "Please select an image to upload.";
            return Page();
        }

        if (ImageFile.Length > MaximumFileSize)
        {
            UploadError = "Images must be 2 MB or smaller.";
            return Page();
        }

        var extension = Path.GetExtension(ImageFile.FileName).ToLowerInvariant(); // gets the file extension of the uploaded image and converts it to lowercase

        if (!AllowedExtensions.Contains(extension)) // returns an error if the uploaded image file extension is not in the list of allowed extensions
        {
            UploadError = "Only JPG and PNG images are supported.";
            return Page();
        }

        var uploadDirectory = Path.Combine(_environment.WebRootPath, "uploads"); // gets the path to the uploads directory in the web root and creates it if it doesn't exist
        Directory.CreateDirectory(uploadDirectory);

        var storedFileName = $"{Guid.NewGuid():N}{extension}"; // generates a unique file name for the uploaded image using a GUID and the original file extension
        var filePath = Path.Combine(uploadDirectory, storedFileName); // gets the full path to the uploaded image file in the uploads directory

        await using var fileStream = new FileStream(filePath, FileMode.CreateNew); // creates a new file stream to write the uploaded image file to the uploads directory
        await ImageFile.CopyToAsync(fileStream); // copies the uploaded image file to the file stream, which writes it to the uploads directory

        Images.Add(new ImageItem
        {
            FileName = storedFileName,
            Url = $"/uploads/{storedFileName}",
            UploadedAt = DateTime.UtcNow
        });

        await SaveImagesAsync();

        TempData["UploadMessage"] = "Image uploaded successfully.";

        return RedirectToPage();
    }

    private void LoadImages() // method that loads the list of uploaded images from a JSON file in the data directory
    {
        var dataDirectory = Path.Combine(_environment.ContentRootPath, "data");
        Directory.CreateDirectory(dataDirectory);

        if (System.IO.File.Exists(MetadataPath))
        {
            var json = System.IO.File.ReadAllText(MetadataPath);

            Images = JsonSerializer.Deserialize<List<ImageItem>>( // deserializes the JSON file into a list of ImageItem objects and assigns it to the Images property
                json,
                JsonOptions) ?? [];

            return;
        }

        Images = [];
    }
    private async Task SaveImagesAsync() // method that saves the list of uploaded images to a JSON file in the data directory
    {
        var dataDirectory = Path.Combine(_environment.ContentRootPath, "data");
        Directory.CreateDirectory(dataDirectory);

        var json = JsonSerializer.Serialize(Images, JsonOptions);

        await System.IO.File.WriteAllTextAsync(MetadataPath, json);
    }

    public class ImageItem // class that represents an uploaded image with its file name, URL, and upload timestamp
    {
        public required string FileName { get; init; }

        public required string Url { get; init; }

        public DateTime UploadedAt { get; init; }
    }
}