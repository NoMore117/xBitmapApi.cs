  public class xBitmapApi
  {
      #region "Get Icon"

      public static System.Drawing.Icon GetIcon(string ifullpath)
      {

          //System.Drawing.Icon icon = null;
          //needed to get a handle to our icon
          SHFILEINFO shinfo = new SHFILEINFO();

          //If we have an actual path, then we pass a string
          if (ifullpath.Length > 0)
          {
              //get the icon and display name
              SHGetFileInfo(ifullpath, 0, ref shinfo, (uint)Marshal.SizeOf(shinfo), SHGFI_ICON | SHGFI_ICON | SHGFI_DISPLAYNAME);
          }
          else
          {
              //If we get a blank path we assume the root of our file system, so we get a pidl to "My Computer"

              //Get a pidl to my computer
              IntPtr tempPidl = System.IntPtr.Zero;
              SHGetSpecialFolderLocation(0, CSIDL_DRIVES, ref tempPidl);

              //get the icon and display name
              SHGetFileInfo(tempPidl, 0, ref shinfo, (uint)Marshal.SizeOf(shinfo), SHGFI_ICON | SHGFI_ICON);

              //free our pidl
              Marshal.FreeCoTaskMem(tempPidl);
          }
          System.Drawing.Icon icon = SystemIcons.Application;
          try
          {
              //create the managed icon
              icon = (Icon)System.Drawing.Icon.FromHandle(shinfo.hIcon).Clone();

          }
          catch (Exception ex)
          {  // Catch Path too long (file name has lenght more than 256 character
              icon = SystemIcons.Error;
          }
          //dispose of the old icon
          DestroyIcon(shinfo.hIcon);
          return icon;
      }

      internal const uint SHGFI_ICON = 0x100;
      internal const uint SHGFI_SMALLICON = 0x1;
      internal const uint SHGFI_DISPLAYNAME = 0x200;
      internal const uint SHGFI_PIDL = 0x8;

      internal const uint CSIDL_DRIVES = 0x11;

      [DllImport("shell32.dll")]
      internal static extern IntPtr SHGetFileInfo(
                                  string pszPath,
                                  uint dwFileAttributes,
                                  ref SHFILEINFO psfi,
                                  uint cbSizeFileInfo,
                                  uint uFlags);

      [DllImport("shell32.dll")]
      internal static extern IntPtr SHGetFileInfo(
                                  IntPtr pidl,
                                  uint dwFileAttributes,
                                  ref SHFILEINFO psfi,
                                  uint cbSizeFileInfo,
                                  uint uFlags);

      [DllImport("shell32.dll")]
      internal static extern int SHGetSpecialFolderLocation(
                                  int hwndOwner,
                                  uint nSpecialFolder,
                                  ref IntPtr pidl);

      [DllImport("user32.dll")]
      internal static extern bool DestroyIcon(IntPtr hIcon);


      [StructLayout(LayoutKind.Sequential)]
      internal struct SHFILEINFO
      {
          public IntPtr hIcon;
          public int iIcon;
          public uint dwAttributes;
          [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
          public string szDisplayName;
          [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
          public string szTypeName;
      };


      #endregion

      #region " GetThumbnnail_LocalImage"

      /*
       * --- Shell Thumbs ---
       * 
       * https://github.com/rlv-dan/ShellThumbs
       * 
       * Use the Windows Shell API to extract thumbnails and icons for files
       * 
       * Original from http://stackoverflow.com/questions/21751747/extract-thumbnail-for-any-file-in-windows
       * I took above code and packaged it together with some tweaks and enhancements, plus comments and other findings along the way.
       * 
       * Usage:
       *   Bitmap thumbnail_or_icon = ShellThumbs.MinaXyz.GetThumbnail( @"c:\temp\video.avi", 64, 64, ThumbnailOptions.None );
       *   Bitmap thumbnail_or_null = ShellThumbs.MinaXyz.GetThumbnail( @"c:\temp\video.avi", 64, 64, ThumbnailOptions.ThumbnailOnly );
       *   Bitmap icon = ShellThumbs.MinaXyz.GetThumbnail( @"c:\temp\video.avi", 64, 64, ThumbnailOptions.IconOnly );
       *
       * Notes:
       *   Normally, GetThumbnail returns the thumbnail if available, else the file icon.
       *   If using the ThumbnailOnly flag, GetThumbnail will return null for files that does not have a thumbnail handler.
       * 
       */

      [Flags]
      public enum ThumbnailOptions    // IShellItemImageFactory Flags: https://msdn.microsoft.com/en-us/library/windows/desktop/bb761082%28v=vs.85%29.aspx
      {
          None = 0x00,                // Shrink the bitmap as necessary to fit, preserving its aspect ratio. Returns thumbnail if available, else icon.
          BiggerSizeOk = 0x01,        // Passed by callers if they want to stretch the returned image themselves. For example, if the caller passes an icon size of 80x80, a 96x96 thumbnail could be returned. This action can be used as a performance optimization if the caller expects that they will need to stretch the image. Note that the Shell implementation of IShellItemImageFactory performs a GDI stretch blit. If the caller wants a higher quality image stretch than provided through that mechanism, they should pass this flag and perform the stretch themselves.
          InMemoryOnly = 0x02,        // Return the item only if it is already in memory. Do not access the disk even if the item is cached. Note that this only returns an already-cached icon and can fall back to a per-class icon if an item has a per-instance icon that has not been cached. Retrieving a thumbnail, even if it is cached, always requires the disk to be accessed, so GetImage should not be called from the UI thread without passing SIIGBF_MEMORYONLY.
          IconOnly = 0x04,            // Return only the icon, never the thumbnail.
          ThumbnailOnly = 0x08,       // Return only the thumbnail, never the icon. Note that not all items have thumbnails, so SIIGBF_THUMBNAILONLY will cause the method to fail in these cases.
          InCacheOnly = 0x10,         // Allows access to the disk, but only to retrieve a cached item. This returns a cached thumbnail if it is available. If no cached thumbnail is available, it returns a cached per-instance icon but does not extract a thumbnail or icon.
          Win8CropToSquare = 0x20,    // Introduced in Windows 8. If necessary, crop the bitmap to a square.
          Win8WideThumbnails = 0x40,  // Introduced in Windows 8. Stretch and crop the bitmap to a 0.7 aspect ratio.
          Win8IconBackground = 0x80,  // Introduced in Windows 8. If returning an icon, paint a background using the associated app's registered background color.
          Win8ScaleUp = 0x100         // Introduced in Windows 8. If necessary, stretch the bitmap so that the height and width fit the given size.
      }

      private const string IShellItem2Guid = "7E9FB0D3-919F-4307-AB2E-9B1860310C93";

      [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
      internal static extern int SHCreateItemFromParsingName(
          [MarshalAs(UnmanagedType.LPWStr)] string path,
          // The following parameter is not used - binding context.
          IntPtr pbc,
          ref Guid riid,
          [MarshalAs(UnmanagedType.Interface)] out IShellItem shellItem);

      [DllImport("gdi32.dll")]
      [return: MarshalAs(UnmanagedType.Bool)]
      internal static extern bool DeleteObject(IntPtr hObject);

      [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)]
      public static extern unsafe IntPtr memcpy(void* dst, void* src, UIntPtr count);

      public static Bitmap GetThumbnail(string fileName, int width, int height, ThumbnailOptions options)
      {
          if (!File.Exists(fileName) && !Directory.Exists(fileName))
          {
              //throw new FileNotFoundException();
          }

          Bitmap clonedBitmap = null;
          IntPtr hBitmap = new IntPtr();

          try
          {
              if (fileName.Length < 260)
                  //    fileName = @"\\?\" + fileName;
                  hBitmap = GetHBitmap(fileName, width, height, options);
              else
                  // hBitmap = GetHBitmap(Path.GetFullPath(@"\\?\" + fileName), width, height, options);
                  hBitmap = GetHBitmap(@"\\?\" + fileName, width, height, options);

              // Original code returned the bitmap directly:
              // return GetBitmapFromHBitmap( hBitmap );
              // I'm making a clone first, so I can dispose of the original bitmap.
              // The returned clone should be managed and not need disposing of. (I think...)
              Bitmap thumbnail = GetBitmapFromHBitmap(hBitmap);
              clonedBitmap = thumbnail.Clone() as Bitmap;
              thumbnail.Dispose();
          }
          catch (System.Runtime.InteropServices.COMException ex)
          {
              if (ex.ErrorCode == -2147175936 && options == ThumbnailOptions.ThumbnailOnly) // -2147175936 == 0x8004B200
              {
                  clonedBitmap = null;
              }
              else
              {
                  throw;
              }
          }
          // catch (System.IO.PathTooLongException ex) { }
          finally
          {
              // delete HBitmap to avoid memory leaks
              DeleteObject(hBitmap);
          }

          return clonedBitmap;
      }

      internal static Bitmap GetBitmapFromHBitmap(IntPtr nativeHBitmap)
      {
          Bitmap bmp = Image.FromHbitmap(nativeHBitmap);

          if (Image.GetPixelFormatSize(bmp.PixelFormat) < 32)
              return bmp;
          return CreateAlphaBitmap(bmp, PixelFormat.Format32bppArgb);
      }

      internal static unsafe Bitmap CreateAlphaBitmap(Bitmap srcBitmap, PixelFormat targetPixelFormat)
      {
          var result = new Bitmap(srcBitmap.Width, srcBitmap.Height, targetPixelFormat);

          var bmpBounds = new Rectangle(0, 0, srcBitmap.Width, srcBitmap.Height);
          var srcData = srcBitmap.LockBits(bmpBounds, ImageLockMode.ReadOnly, srcBitmap.PixelFormat);
          var destData = result.LockBits(bmpBounds, ImageLockMode.ReadOnly, targetPixelFormat);

          var srcDataPtr = (byte*)srcData.Scan0;
          var destDataPtr = (byte*)destData.Scan0;

          try
          {
              for (int y = 0; y <= srcData.Height - 1; y++)
              {
                  for (int x = 0; x <= srcData.Width - 1; x++)
                  {
                      //this is really important because one stride may be positive and the other negative
                      var position = srcData.Stride * y + 4 * x;
                      var position2 = destData.Stride * y + 4 * x;

                      memcpy(destDataPtr + position2, srcDataPtr + position, (UIntPtr)4);
                  }
              }
          }
          finally
          {
              srcBitmap.UnlockBits(srcData);
              result.UnlockBits(destData);
          }

          using (srcBitmap)
              return result;
      }

      private static IntPtr GetHBitmap(string fileName, int width, int height, ThumbnailOptions options)
      {
          IShellItem nativeShellItem;
          Guid shellItem2Guid = new Guid(IShellItem2Guid);
          int retCode = SHCreateItemFromParsingName(fileName, IntPtr.Zero, ref shellItem2Guid, out nativeShellItem);

          if (retCode != 0)
              throw Marshal.GetExceptionForHR(retCode); //  File name is not valid

          NativeSize nativeSize = new NativeSize();
          nativeSize.Width = width;
          nativeSize.Height = height;

          IntPtr hBitmap;
          HResult hr = ((IShellItemImageFactory)nativeShellItem).GetImage(nativeSize, options, out hBitmap);

          Marshal.ReleaseComObject(nativeShellItem);

          if (hr == HResult.Ok) return hBitmap;
          throw Marshal.GetExceptionForHR((int)hr);
      }

      [ComImport]
      [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
      [Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
      internal interface IShellItem
      {
          void BindToHandler(IntPtr pbc,
              [MarshalAs(UnmanagedType.LPStruct)] Guid bhid,
              [MarshalAs(UnmanagedType.LPStruct)] Guid riid,
              out IntPtr ppv);

          void GetParent(out IShellItem ppsi);
          void GetDisplayName(SIGDN sigdnName, out IntPtr ppszName);
          void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
          void Compare(IShellItem psi, uint hint, out int piOrder);

      }

      internal enum SIGDN : uint
      {
          NORMALDISPLAY = 0,
          PARENTRELATIVEPARSING = 0x80018001,
          PARENTRELATIVEFORADDRESSBAR = 0x8001c001,
          DESKTOPABSOLUTEPARSING = 0x80028000,
          PARENTRELATIVEEDITING = 0x80031001,
          DESKTOPABSOLUTEEDITING = 0x8004c000,
          FILESYSPATH = 0x80058000,
          URL = 0x80068000
      }

      internal enum HResult
      {
          Ok = 0x0000,
          False = 0x0001,
          InvalidArguments = unchecked((int)0x80070057),
          OutOfMemory = unchecked((int)0x8007000E),
          NoInterface = unchecked((int)0x80004002),
          Fail = unchecked((int)0x80004005),
          ElementNotFound = unchecked((int)0x80070490),
          TypeElementNotFound = unchecked((int)0x8002802B),
          NoObject = unchecked((int)0x800401E5),
          Win32ErrorCanceled = 1223,
          Canceled = unchecked((int)0x800704C7),
          ResourceInUse = unchecked((int)0x800700AA),
          AccessDenied = unchecked((int)0x80030005)
      }

      [ComImport]
      [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
      [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
      internal interface IShellItemImageFactory
      {
          [PreserveSig]
          HResult GetImage(
              [In, MarshalAs(UnmanagedType.Struct)] NativeSize size,
              [In] ThumbnailOptions flags,
              [Out] out IntPtr phbm);
      }

      [StructLayout(LayoutKind.Sequential)]
      internal struct NativeSize
      {
          private int width;
          private int height;

          public int Width
          {
              set { width = value; }
          }

          public int Height
          {
              set { height = value; }
          }
      }

      [StructLayout(LayoutKind.Sequential)]
      public struct RGBQUAD
      {
          public byte rgbBlue;
          public byte rgbGreen;
          public byte rgbRed;
          public byte rgbReserved;
      }
      #endregion

      public static Bitmap xDrawString_To_Bitmap(string pstr, Font pfont, 
          int pwidth, int pheight, 
          Color colorline, Color colorbackground)
      {

          Bitmap bmp = new Bitmap(pwidth, pheight);
          using (Graphics graphics = Graphics.FromImage(bmp))
          {
              //if (colorbackground != Color.Transparent)
              //{
                  graphics.FillRectangle(new SolidBrush(colorbackground), 1,1, bmp.Width - 2, bmp.Height - 2);
              //}
              // Create a StringFormat object with the each line of text, and the block of text centered on the page.

              StringFormat stringFormat = new StringFormat();
              stringFormat.Alignment = StringAlignment.Center;
              stringFormat.LineAlignment = StringAlignment.Center;

              // Create our brushes
              SolidBrush textBrush = new SolidBrush(colorline);

              // Draw our string to the bitmap using our graphics object
              graphics.DrawString(pstr, pfont, textBrush, bmp.Width / 2, bmp.Height / 2, stringFormat);

              // Flush
              graphics.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);

              // Save our image.
              //img.Save("myImage.bmp", System.Drawing.Imaging.ImageFormat.Bmp);

              // Clean up
              textBrush.Dispose();
              graphics.Dispose();
          }
          return bmp;
      }
      public static Image GetThumbnnail_LocalImage(string pfile, int pwidth, int pheight)
      {
          Image thumb = null;
          Image image = Image.FromFile(pfile);
          if (image.Height > pheight)
              thumb = image.GetThumbnailImage(pwidth, pheight, () => false, IntPtr.Zero);
          else
           if (image.Width < 32)
              thumb = image.GetThumbnailImage(32, 32, () => false, IntPtr.Zero);
          else
              thumb = image;

          return thumb;
      }

      public static Bitmap resizeImage_2(Image image, int maxWidth, int maxHeight)
      {
          Bitmap bmp = new Bitmap(image);
          double ratio = 0;
          if (image.Height >= image.Width)
          {
              ratio = (double)maxHeight / image.Height;
          }
          else
          {
              ratio = (double)maxWidth / image.Width;
          }

          var newWidth = (int)(image.Width * ratio);
          var newHeight = (int)(image.Height * ratio);
          var newImage = new Bitmap(newWidth, newHeight);


          var destRect = new Rectangle(0, 0, newWidth, newHeight);
          newImage.SetResolution(image.HorizontalResolution, image.HorizontalResolution);

          using (var graphics = Graphics.FromImage(newImage))
          {
              graphics.FillRectangle(new SolidBrush(Color.Blue), 0, 0, newWidth, newHeight);
              graphics.CompositingMode = CompositingMode.SourceCopy;
              graphics.CompositingQuality = CompositingQuality.HighQuality;
              graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
              graphics.SmoothingMode = SmoothingMode.HighQuality;
              graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

              using (var wrapMode = new ImageAttributes())
              {
                  wrapMode.SetWrapMode(WrapMode.TileFlipXY);
                  graphics.DrawImage(image, destRect, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, wrapMode);
              }
          }

          return newImage;
      }

      public static GraphicsPath GetGraphicsPath_of_Bitmap(Bitmap ibmp)
      {

          GraphicsPath gp = new GraphicsPath();
          for (int x = 0; x < ibmp.Width; x++)
          {
              for (int y = 0; y < ibmp.Height; y++)
              {
                  if (ibmp.GetPixel(x, y).A > 0) // Check for non-transparent pixels
                  {
                      gp.AddRectangle(new Rectangle(x, y, 1, 1));
                  }
              }
          }
          return gp;
      }


      // Calculate the graphics path that representing the figure in the bitmap 
      // excluding the transparent color which is the top left pixel.
      // Color colorTransparent = bitmap.GetPixel(0, 0);
      public static GraphicsPath xGraphicsPath_Of_Bitmap_2(Bitmap bitmap, Color pcolorTransparent)
      {
          // Create GraphicsPath for our bitmap calculation
          GraphicsPath graphicsPath = new GraphicsPath();

          // Use the top left pixel as our transparent color
         // Color colorTransparent = bitmap.GetPixel(0, 0);

          // This is to store the column value where an opaque pixel is first found.
          // This value will determine where we start scanning for trailing 
          // opaque pixels.
          int colOpaquePixel = 0;

          // Go through all rows (Y axis)
          for (int row = 0; row < bitmap.Height; row++)
          {
              // Reset value
              colOpaquePixel = 0;

              // Go through all columns (X axis)
              for (int col = 0; col < bitmap.Width; col++)
              {
                  // If this is an opaque pixel, mark it and search 
                  // for anymore trailing behind
                  if (bitmap.GetPixel(col, row) != pcolorTransparent)
                  {
                      // Opaque pixel found, mark current position
                      colOpaquePixel = col;

                      // Create another variable to set the current pixel position
                      int colNext = col;

                      // Starting from current found opaque pixel, search for 
                      // anymore opaque pixels trailing behind, until a transparent
                      // pixel is found or minimum width is reached
                      for (colNext = colOpaquePixel; colNext < bitmap.Width; colNext++)
                          if (bitmap.GetPixel(colNext, row) == pcolorTransparent)
                              break;

                      // Form a rectangle for line of opaque pixels found and 
                      // add it to our graphics path
                      graphicsPath.AddRectangle(new Rectangle(colOpaquePixel,
                                                 row, colNext - colOpaquePixel, 1));

                      // No need to scan the line of opaque pixels just found
                      col = colNext;
                  }
              }
          }

          // Return calculated graphics path
          return graphicsPath;
      }

      public static GraphicsPath xGraphicsPath_Form_File(string filename, Color pcolorTransparent)
      {
          Bitmap bitmap = (Bitmap)Image.FromFile(filename);
          return xGraphicsPath_Of_Bitmap_2(bitmap, pcolorTransparent);
      }

      public static void xMakeRegion_Control(ref Control pctl, Bitmap pbmp, Color pcolorTransparent)
      {

          pctl.Region = new Region(xGraphicsPath_Of_Bitmap_2(pbmp, pcolorTransparent));

      }
      public static void xMakeRegion_Control(ref Control pctl, string pfilepath, Color pcolorTransparent)
      {
          pctl.Region = new Region(xGraphicsPath_Form_File(pfilepath, pcolorTransparent));
      }

      public static Bitmap xAnalogClock(
     Size xsize,
     DateTime xtime,
     Font xfont,
     int xBorderSize,
     Color xBackgrp,
     Color xNumber,
     Color xHr,
     Color xMin,
     Color xSec)
      {
          double PI = Math.PI;
          Bitmap xbitmap = new Bitmap(xsize.Width, xsize.Height);
          Graphics g = Graphics.FromImage(xbitmap);
          Pen pen = new Pen(xNumber, xBorderSize);
          Point xy0 = new Point(xsize.Width / 2, xsize.Height / 2);
          int _r = xsize.Width / 2;
          // Draw board
          if (xBorderSize > 0)
          {
              Point p1 = new Point(xy0.X + (int)(Math.Round(_r * Math.Cos(0))),
                 xy0.Y + (int)(Math.Round(_r * (Math.Sin(0)))));

              for (int ii = 0; ii < 360; ii++)
              {
                  Point p2 = new Point(xy0.X + (int)(Math.Round(_r * Math.Cos(PI * ii * 6 / 180))),
                 xy0.Y + (int)(Math.Round(_r * (Math.Sin(-PI * ii * 6 / 180)))));

                  g.DrawLine(pen, p1, p2);
                  p1 = p2;

              }
              // g.DrawEllipse(pen, 2, 2, xsize.Width - 4, xsize.Height - 4);
          }
          _r -= 20;
          // ve so gio
          for (int i = 0; i < 60; i++)
          {
              //  int _rrrr = _r ;
              Point pp = new Point(xy0.X + (int)(Math.Round(_r * Math.Cos(PI * i * 6 / 180)) - 15),
                              xy0.Y + (int)(Math.Round(_r * (Math.Sin(-PI * i * 6 / 180)))) - 10);
              if (i % 5 == 0)  // Ve So
              {
                  int j = i / 5;
                  int ss = 12 - j + 3; if (ss > 12) ss = ss - 12;
                  if (ss == 12 | ss == 3 | ss == 6 | ss == 9)
                  {
                      Font ff = new Font(xfont.FontFamily, xfont.Size + 3, FontStyle.Bold);
                      g.DrawString(ss.ToString(), ff, new SolidBrush(Color.DarkMagenta), pp);
                  }
                  else
                  {
                      g.DrawString(ss.ToString(), xfont, new SolidBrush(xNumber), pp);
                  }
              }
              // Ve Dau Cham
              int _rcham = _r - 20;
              Point paa = new Point(
                  xy0.X + (int)(Math.Round(_rcham * Math.Cos(PI * (i - 180) * 6 / 180))),
                  xy0.Y - (int)(Math.Round(_rcham * (Math.Sin(-PI * (i + 180) * 6 / 180)))));

              g.FillEllipse(new SolidBrush(Color.YellowGreen), paa.X - 2, paa.Y - 2, 5, 5);

          }

          _r = _r - 20;

          // Ve gio
          int _hr = xtime.Hour;
          if (_hr > 12)
          {
              _hr -= 12;
          }
          _hr = _hr * 5 - 13;

          pen.Width = 8;
          pen.Color = Color.Orange;
          Point phr = new Point(
              xy0.X + (int)(Math.Round(_r * Math.Cos(PI * (_hr - 180) * 6 / 180))),
               xy0.Y - (int)(Math.Round(_r * (Math.Sin(-PI * (_hr + 180) * 6 / 180)))));
          pen.Width = 8;
          pen.Color = Color.Red;
          g.DrawLine(pen, xy0, phr);

          _r += 10;
          //// Ve phut
          int _min = xtime.Minute - 15;
          Point pmin = new Point(
             xy0.X + (int)(Math.Round(_r * Math.Cos(PI * (_min - 180) * 6 / 180))),
              xy0.Y - (int)(Math.Round(_r * (Math.Sin(-PI * (_min + 180) * 6 / 180)))));
          pen.Width = 5;
          pen.Color = Color.Olive;
          g.DrawLine(pen, xy0, pmin);


          //Ve giay
          int _sec = xtime.Second - 15;
          Point psec = new Point(
              xy0.X + (int)(Math.Round(_r * Math.Cos(PI * (_sec - 180) * 6 / 180))),
               xy0.Y - (int)(Math.Round(_r * (Math.Sin(-PI * (_sec + 180) * 6 / 180)))));
          pen.Width = 2;
          pen.Color = Color.Blue;
          g.DrawLine(pen, xy0, psec);

          // Ve Tam dong ho
          g.FillEllipse(new SolidBrush(Color.YellowGreen), xy0.X - 10, xy0.Y - 10, 20, 20);
          g.FillEllipse(new SolidBrush(Color.Red), xy0.X - 3, xy0.Y - 3, 6, 6);

          return xbitmap;
      }


    public static  void xVe_Hinh_N_Canh(Point pLocation, int pw, int ph, 
        int _SoCanh, int _GocXoay, bool _TheoChieuKimDongHo, 
        Color pcolor, Color pFillColor, Graphics gp)
      {
          Pen pen = new Pen(pcolor, 2); // Blue pen with 2 pixels thickness

          // Center of the star
          int centerX = pLocation.X + pw / 2;
          int centerY = pLocation.Y + ph / 2;

          // Outer radius of the star
          float outerRadius = Math.Min(pw / 2, ph / 2);

          PointF[] points = new PointF[_SoCanh]; // 5 outer points, 5 inner points

          for (int i = 0; i < _SoCanh; i++)
          {

              double angle = Math.PI / 2 + i * 2 * Math.PI / _SoCanh; // Start at top, 36 degrees per point

              if (_TheoChieuKimDongHo)
              {
                  points[i] = new PointF(
                      (float)(centerX + outerRadius * Math.Cos(angle - Math.PI * _GocXoay / 180)),
                      (float)(centerY - outerRadius * Math.Sin(angle - Math.PI * _GocXoay / 180)) // Y-axis is inverted in Graphics
                  );
              }
              else
              {
                  points[i] = new PointF(
                      (float)(centerX + outerRadius * Math.Cos(angle + Math.PI * _GocXoay / 180)),
                      (float)(centerY - outerRadius * Math.Sin(angle + Math.PI * _GocXoay / 180)) // Y-axis is inverted in Graphics
                  );

              }
          }

          gp.DrawPolygon(pen, points); // Draw the star using the calculated points
          if (pFillColor != Color.Transparent) { 
              gp.FillPolygon(new SolidBrush(pFillColor), points);
          }
          // Ve Tam
          gp.DrawEllipse(Pens.Red, pLocation.X, pLocation.Y, pw, ph);

          pen.Dispose();
      }

      public static void xVe_Hinh_NgoiSao_N_Canh(Point pLocation, int pw, int ph,
         int _SoCanh, int _GocXoay, bool _TheoChieuKimDongHo,
         Color pcolor, Color pFillColor, Graphics gp)
      {
          Pen pen = new Pen(Color.Blue, 2); // Blue pen with 2 pixels thickness

          // Center of the star
          int centerX = pw / 2;
          int centerY = ph / 2;

          // Outer radius of the star
          float outerRadius = Math.Min(pw / 2 - 2, ph / 2 - 2);
          // Inner radius of the star (adjust for desired pointiness)
          float innerRadius = (int)(outerRadius * 1f / 2);

          PointF[] points = new PointF[_SoCanh * 2]; // 5 outer points, 5 inner points

          for (int i = 0; i < _SoCanh * 2; i++)
          {
              double angle = Math.PI / 2 + i * Math.PI / _SoCanh; // Start at top, 36 degrees per point
              float radius = (i % 2 == 0) ? outerRadius : innerRadius;

              if (_TheoChieuKimDongHo)
              {
                  points[i] = new PointF(
                      (float)(centerX + radius * Math.Cos(angle - Math.PI * _GocXoay / 180)),
                      (float)(centerY - radius * Math.Sin(angle - Math.PI * _GocXoay / 180)) // Y-axis is inverted in Graphics
                  );
              }
              else
              {
                  points[i] = new PointF(
                      (float)(centerX + radius * Math.Cos(angle + Math.PI * _GocXoay / 180)),
                      (float)(centerY - radius * Math.Sin(angle + Math.PI * _GocXoay / 180)) // Y-axis is inverted in Graphics
                  );

              }
          }

          gp.DrawPolygon(pen, points); // Draw the star using the calculated points

          if (pFillColor != Color.Transparent)
          {
              gp.FillPolygon(new SolidBrush(pFillColor), points);
          }

          pen.Dispose();
      }

  }
