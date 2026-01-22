using System;
using System.Collections.Generic;
using System.IO.Compression;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ICSharpCode.SharpZipLib.Zip;
using ParamLib;
using System.Threading;

namespace IndustrialLocationSystem.LogManager.Utils
{
    public class GZipHelper
    {

        /// <summary>
        /// 压缩字符串
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public static string Compress(string value)
        {
            try
            {
                string data = string.Empty;
                byte[] byteArray = Encoding.Default.GetBytes(value);
                using (MemoryStream ms = new MemoryStream())
                {
                    using (GZipStream sw = new GZipStream(ms, CompressionMode.Compress))
                    {
                        sw.Write(byteArray, 0, byteArray.Length);
                    }
                    data = Convert.ToBase64String(ms.ToArray());
                }
                return data;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        /// <summary>
        /// 字符串解压缩
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public static string Decompress(string value)
        {
            try
            {
                string data = string.Empty;
                byte[] bytes = Convert.FromBase64String(value);
                using (MemoryStream msReader = new MemoryStream())
                {
                    using (MemoryStream ms = new MemoryStream(bytes))
                    {
                        using (GZipStream zip = new GZipStream(ms, CompressionMode.Decompress))
                        {
                            byte[] buffer = new byte[1024];
                            int readLen = 0;
                            while ((readLen = zip.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                msReader.Write(buffer, 0, readLen);
                            }
                        }
                    }
                    data = Encoding.Default.GetString(msReader.ToArray());
                }
                return data;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        /// <summary>
        /// 压缩文件
        /// </summary>
        /// <param name="files"></param>
        /// <param name="outStream"></param>
        /// <param name="pwd"></param>
        /// <returns></returns>
        public static dynamic Zip(string[] files, ZipOutputStream outStream, string pwd)
        {
            try
            {
                for (int i = 0; i < files.Length; i++)
                {
                    if (!File.Exists(files[i]))
                    {
                        throw new Exception("文件不存在");
                    }
                    using (FileStream fs = File.Open(files[i], FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        byte[] buffer = new byte[fs.Length];
                        fs.Read(buffer, 0, buffer.Length);
                        if (!string.IsNullOrWhiteSpace(pwd))
                        {
                            outStream.Password = pwd;
                        }
                        ZipEntry ZipEntry = new ZipEntry(Path.GetFileName(files[i]));
                        outStream.PutNextEntry(ZipEntry);
                        outStream.Write(buffer, 0, buffer.Length);
                    }
                }

                return new { result = true, msg = "压缩成功" };
            }
            catch (Exception ex)
            {
                return new { result = false, msg = "压缩失败:" + ex.Message };
            }
        }

        /// <summary>
        /// 压缩文件列表到 ZIP 文件中，保留层级结构。
        /// </summary>
        /// <param name="filePaths">要压缩的文件路径列表。</param>
        /// <param name="basePath">文件的根目录，用于计算相对路径。</param>
        /// <param name="outputZipPath">输出的 ZIP 文件路径。</param>
        public static dynamic ZipFilesWithDirectory(List<string> filePaths, string basePath, string outputZipPath)
        {
            string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            try
            {
                if (filePaths == null || filePaths.Count == 0)
                {
                    throw new ArgumentException("文件路径列表不能为空！");
                }

                Directory.CreateDirectory(tempDir);

                List<string> copiedFilePaths = new List<string>();

                // 拷贝文件到临时目录，并保留原始层级，由于日志文件存在被软件占用的情况，采用拷贝文件再压缩的方式解决
                foreach (var filePath in filePaths)
                {
                    if (File.Exists(filePath))
                    {
                        string relativePath = Path.GetRelativePath(basePath, filePath);

                        string tempFilePath = Path.Combine(tempDir, relativePath);
                        Directory.CreateDirectory(Path.GetDirectoryName(tempFilePath));

                        // 拷贝文件到临时目录
                        File.Copy(filePath, tempFilePath, true);
                        copiedFilePaths.Add(tempFilePath);
                    }
                }

                // 创建输出的 ZIP 文件流
                using (FileStream zipFileStream = new FileStream(outputZipPath, FileMode.Create))
                using (ZipOutputStream zipStream = new ZipOutputStream(zipFileStream))
                {
                    zipStream.SetLevel(9); // 设置最高压缩级别

                    foreach (string copiedFilePath in copiedFilePaths)
                    {
                        // 计算临时文件在 ZIP 中的路径（相对路径）
                        string relativePath = Path.GetRelativePath(tempDir, copiedFilePath);

                        ZipEntry entry = new ZipEntry(relativePath)
                        {
                            DateTime = File.GetLastWriteTime(copiedFilePath),
                            Size = new FileInfo(copiedFilePath).Length
                        };

                        zipStream.PutNextEntry(entry);

                        using (FileStream fileStream = File.OpenRead(copiedFilePath))
                        {
                            fileStream.CopyTo(zipStream);
                        }

                        zipStream.CloseEntry();
                    }

                    zipStream.Finish();
                }

                return new { result = true, msg = "压缩成功" };
            }
            catch (Exception ex)
            {
                return new { result = false, msg = "压缩失败: " + ex.Message };
            }
            finally
            {
                // 清理临时目录
                if (Directory.Exists(tempDir))
                {
                    try
                    {
                        Directory.Delete(tempDir, true);
                    }
                    catch
                    {
                    }
                }
            }
        }

        public static async Task<dynamic> ZipFilesWithDirectoryAsync(List<string> filePaths,
                                                                     string basePath,
                                                                     string outputZipPath,
                                                                     IProgress<double> progress = null,
                                                                     CancellationToken cancellationToken = default)
        {
            string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            try
            {
                if (filePaths == null || filePaths.Count == 0)
                {
                    throw new ArgumentException("文件路径列表不能为空！");
                }

                Directory.CreateDirectory(tempDir);

                List<string> copiedFilePaths = new List<string>();
                int totalFiles = filePaths.Count;
                int processedFiles = 0;

                // 拷贝文件到临时目录，并保留原始层级
                foreach (var filePath in filePaths)
                {
                    cancellationToken.ThrowIfCancellationRequested(); // 检查取消请求

                    if (File.Exists(filePath))
                    {
                        string relativePath = Path.GetRelativePath(basePath, filePath);

                        string tempFilePath = Path.Combine(tempDir, relativePath);
                        Directory.CreateDirectory(Path.GetDirectoryName(tempFilePath));

                        // 拷贝文件到临时目录
                        File.Copy(filePath, tempFilePath, true);
                        copiedFilePaths.Add(tempFilePath);
                    }

                    processedFiles++;
                    progress?.Report((double)processedFiles / totalFiles * 50); // 前 50% 是拷贝阶段
                }

                using (FileStream zipFileStream = new FileStream(outputZipPath, FileMode.Create))
                using (ZipOutputStream zipStream = new ZipOutputStream(zipFileStream))
                {
                    zipStream.SetLevel(9); // 设置最高压缩级别

                    processedFiles = 0;
                    totalFiles = copiedFilePaths.Count;

                    foreach (string copiedFilePath in copiedFilePaths)
                    {
                        cancellationToken.ThrowIfCancellationRequested(); // 检查取消请求

                        // 计算临时文件在 ZIP 中的路径（相对路径）
                        string relativePath = Path.GetRelativePath(tempDir, copiedFilePath);

                        ZipEntry entry = new ZipEntry(relativePath)
                        {
                            DateTime = File.GetLastWriteTime(copiedFilePath),
                            Size = new FileInfo(copiedFilePath).Length
                        };

                        zipStream.PutNextEntry(entry);

                        using (FileStream fileStream = File.OpenRead(copiedFilePath))
                        {
                            await fileStream.CopyToAsync(zipStream, cancellationToken);
                        }

                        zipStream.CloseEntry();

                        processedFiles++;
                        progress?.Report(50 + (double)processedFiles / totalFiles * 50); // 后 50% 是压缩阶段
                    }

                    zipStream.Finish();
                }

                return new { result = true, msg = "压缩成功" };
            }
            //catch (OperationCanceledException)
            //{
            //    return new { result = false, msg = "操作已取消" };
            //}
            catch (Exception ex)
            {
                return new { result = false, msg = "压缩失败: " + ex.Message };
            }
            finally
            {
                // 清理临时目录
                if (Directory.Exists(tempDir))
                {
                    try
                    {
                        Directory.Delete(tempDir, true);
                    }
                    catch
                    {
                    }
                }
            }
        }

    }
}
