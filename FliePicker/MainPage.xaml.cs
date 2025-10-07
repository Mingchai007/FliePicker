namespace FliePicker;

using System.Collections.ObjectModel;
using System.Threading.Tasks;

public partial class MainPage : ContentPage
{
    List<byte[]> imageByteArray = new List<byte[]>();
    public ObservableCollection<ImageSource> imageList { get; set; }
    bool IsPicker = false;

    public MainPage()
    {
        InitializeComponent();
        imageList = new ObservableCollection<ImageSource>();
        cvImages.ItemsSource = imageList;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (!IsPicker)
        {
            imageByteArray.Clear();
            imageList.Clear();
            LoadImagesFromDevice();
        }
    }

    private void LoadImagesFromDevice()
    {
        string folderPath = Path.Combine(FileSystem.Current.AppDataDirectory, "Images");
        if (Directory.Exists(folderPath))
        {
            var files = Directory.GetFiles(folderPath).OrderBy(x => x).ToList();
            foreach (var file in files)
            {
                imageByteArray.Add(File.ReadAllBytes(file));
                imageList.Add(ImageSource.FromFile(file));
            }
        }
    }

    protected override void OnDisappearing()
    {
        IsPicker = false;
        base.OnDisappearing();
    }

    private void HasImageFolder()
    {
        string folderPath = Path.Combine(FileSystem.Current.AppDataDirectory, "Images");
        if (!Directory.Exists(folderPath))
        {
            Directory.CreateDirectory(folderPath);
        }
    }

    public async Task SaveImage(string filePath, byte[] image)
    {
        using var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write);
        await fileStream.WriteAsync(image, 0, image.Length);
    }

    async void btnPickerImage_Clicked(object sender, EventArgs e)
    {
        PermissionStatus status = await CheckAndRequestReadFilePermission();
        if (status == PermissionStatus.Granted || status == PermissionStatus.Limited)
        {
            var pickResult = await FilePicker.Default.PickAsync(new PickOptions
            {
                FileTypes = FilePickerFileType.Images,
                PickerTitle = "Pick an image"
            });

            if (pickResult != null)
            {
                using var stream = await pickResult.OpenReadAsync();
                var byteArr = StreamToByteArray(stream);
                resultImage.Source = ImageSource.FromStream(() => new MemoryStream(byteArr));

                imageByteArray.Clear();
                imageList.Clear();
                imageByteArray.Add(byteArr);
                imageList.Add(ImageSource.FromStream(() => new MemoryStream(byteArr)));
                IsPicker = true;
            }
        }
        else
        {
            await DisplayAlert("Permission Denied", "Please allow permission to access files", "OK");
        }
    }

    async void btnPickerImages_Clicked(object sender, EventArgs e)
    {
        PermissionStatus status = await CheckAndRequestReadFilePermission();
        if (status == PermissionStatus.Granted || status == PermissionStatus.Limited)
        {
            var pickResult = await FilePicker.Default.PickMultipleAsync(new PickOptions
            {
                FileTypes = FilePickerFileType.Images,
                PickerTitle = "Pick image(s)"
            });

            if (pickResult != null)
            {
                imageByteArray.Clear();
                imageList.Clear();

                foreach (var result in pickResult)
                {
                    var stream = await result.OpenReadAsync();
                    var bytes = StreamToByteArray(stream);
                    imageByteArray.Add(bytes);
                    imageList.Add(ImageSource.FromStream(() => new MemoryStream(bytes)));
                }

                IsPicker = true;
            }
        }
        else
        {
            await DisplayAlert("Permission Denied", "Please allow permission to access files", "OK");
        }
    }

    async void btnSaveImage_Clicked(object sender, EventArgs e)
    {
        if (IsPicker && imageByteArray.Count > 0)
        {
            HasImageFolder();
            string mainDir = Path.Combine(FileSystem.Current.AppDataDirectory, "Images");

            foreach (var image in imageByteArray)
            {
                string fileName = $"{Guid.NewGuid()}.png";
                string fullPath = Path.Combine(mainDir, fileName);
                await SaveImage(fullPath, image);
            }

            await DisplayAlert("Success", $"Images saved successfully: {imageByteArray.Count} image(s)", "OK");
        }
        else
        {
            await DisplayAlert("Error", "Please pick image(s) to save first.", "OK");
        }
    }

    public byte[] StreamToByteArray(Stream Input)
    {
        using MemoryStream ms = new MemoryStream();
        Input.CopyTo(ms);
        return ms.ToArray();
    }

    public async Task<PermissionStatus> CheckAndRequestReadFilePermission()
    {
        PermissionStatus status = await Permissions.CheckStatusAsync<Permissions.StorageRead>();
        if (status == PermissionStatus.Granted)
            return status;

        if (status == PermissionStatus.Denied && DeviceInfo.Platform == DevicePlatform.iOS)
            return status;

        if (Permissions.ShouldShowRationale<Permissions.StorageRead>())
            await DisplayAlert("Permission Needed", "This app needs permission to access photos.", "OK");

        status = await Permissions.RequestAsync<Permissions.StorageRead>();
        return status;
    }

    private async void DeleteAll_Clicked(object sender, EventArgs e)
    {
        bool answer = await DisplayAlert("Delete All", "Are you sure you want to delete all images?", "Yes", "No");
        if (answer)
        {
            var imgPath = Path.Combine(FileSystem.Current.AppDataDirectory, "Images");
            bool isFile = false;

            foreach (var file in Directory.GetFiles(imgPath))
            {
                File.Delete(file);
                isFile = true;
            }

            if (isFile)
            {
                try
                {
                    Directory.Delete(imgPath, true);
                }
                catch (Exception ex)
                {
                    await DisplayAlert("Error", $"Cannot delete folder: {ex.Message}", "OK");
                }

                imageByteArray.Clear();
                imageList.Clear();
            }

            await DisplayAlert("Success", "All images deleted successfully", "OK");
        }
    }
}
