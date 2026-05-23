using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace ImageEditorPro
{
    public partial class MainWindow : Window
    {
        private BitmapImage originalImage;
        private WriteableBitmap currentBitmap;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void LoadButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp";

            if (dialog.ShowDialog() == true)
            {
                originalImage = new BitmapImage();
                originalImage.BeginInit();
                originalImage.CacheOption = BitmapCacheOption.OnLoad;
                originalImage.UriSource = new Uri(dialog.FileName);
                originalImage.EndInit();

                currentBitmap = new WriteableBitmap(originalImage);
                PreviewImage.Source = currentBitmap;
                SaveButton.IsEnabled = true;
                ApplyButton.IsEnabled = true;
            }
        }

        private void ApplyButton_Click(object sender, RoutedEventArgs e)
        {
            if (originalImage == null) return;

            int width = originalImage.PixelWidth;
            int height = originalImage.PixelHeight;
            int stride = width * 4;
            byte[] pixels = new byte[height * stride];

            originalImage.CopyPixels(pixels, stride, 0);

            float contrast = (float)ContrastSlider.Value;
            float saturation = (float)SaturationSlider.Value;

            for (int i = 0; i < pixels.Length; i += 4)
            {
                float r = pixels[i + 2] / 255f;
                float g = pixels[i + 1] / 255f;
                float b = pixels[i] / 255f;

                float gray = r * 0.299f + g * 0.587f + b * 0.114f;

                r = gray + saturation * (r - gray);
                g = gray + saturation * (g - gray);
                b = gray + saturation * (b - gray);

                r = (r - 0.5f) * contrast + 0.5f;
                g = (g - 0.5f) * contrast + 0.5f;
                b = (b - 0.5f) * contrast + 0.5f;

                pixels[i + 2] = (byte)(Math.Max(0, Math.Min(255, r * 255)));
                pixels[i + 1] = (byte)(Math.Max(0, Math.Min(255, g * 255)));
                pixels[i] = (byte)(Math.Max(0, Math.Min(255, b * 255)));
            }

            float sharpness = (float)SharpnessSlider.Value;
            if (sharpness > 0)
            {
                byte[] result = new byte[pixels.Length];
                Array.Copy(pixels, result, pixels.Length);

                for (int y = 1; y < height - 1; y++)
                {
                    for (int x = 1; x < width - 1; x++)
                    {
                        for (int c = 0; c < 3; c++)
                        {
                            int idx = y * stride + x * 4 + c;
                            float center = pixels[idx];
                            float sum = pixels[idx - stride - 4 + c] + pixels[idx - stride + 4 + c] +
                                       pixels[idx + stride - 4 + c] + pixels[idx + stride + 4 + c] +
                                       pixels[idx - 4 + c] + pixels[idx + 4 + c] +
                                       pixels[idx - stride + c] + pixels[idx + stride + c];
                            float newVal = center + sharpness * 0.3f * (center - (sum / 8f));
                            result[idx] = (byte)(Math.Max(0, Math.Min(255, newVal)));
                        }
                    }
                }
                pixels = result;
            }

            WriteableBitmap processed = new WriteableBitmap(width, height, originalImage.DpiX, originalImage.DpiY, PixelFormats.Bgra32, null);
            processed.WritePixels(new Int32Rect(0, 0, width, height), pixels, stride, 0);

            float scale = (float)SizeSlider.Value;
            if (scale != 1.0f)
            {
                var scaled = new TransformedBitmap(processed, new ScaleTransform(scale, scale));
                currentBitmap = new WriteableBitmap(scaled);
            }
            else
            {
                currentBitmap = processed;
            }

            PreviewImage.Source = currentBitmap;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentBitmap == null) return;

            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "PNG Image|*.png|JPEG Image|*.jpg";

            if (dialog.ShowDialog() == true)
            {
                BitmapEncoder encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(currentBitmap));

                using (var stream = dialog.OpenFile())
                {
                    encoder.Save(stream);
                }
            }
        }

        private void Slider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (originalImage != null)
            {
                ApplyButton_Click(null, null);
            }
        }

    }
}