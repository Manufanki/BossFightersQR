using System;
using System.IO;
using UnityEngine;

public sealed class BossImageStore
{
    private const int MaxImageBytes = 8 * 1024 * 1024;
    private const int MaxImageDimension = 4096;
    private readonly string _rootPath;

    public BossImageStore(string rootPath = null)
    {
        _rootPath = rootPath ?? Path.Combine(Application.persistentDataPath, "Bosses", "Images");
    }

    public bool TryPrepareSave(string bossId, RuntimeImageSelection selection, BossImageDefinition image,
        out ImageSaveTransaction transaction, out string error)
    {
        transaction = null;
        if (selection?.Bytes == null || selection.Bytes.Length == 0 || selection.Bytes.Length > MaxImageBytes)
        {
            error = $"Image must be between 1 byte and {MaxImageBytes / 1024 / 1024} MB.";
            return false;
        }
        if (selection.ContentType != "image/png" && selection.ContentType != "image/jpeg")
        {
            error = "Only PNG and JPEG images are supported.";
            return false;
        }

        try
        {
            string safeId = SafeId(bossId);
            string extension = selection.ContentType == "image/png" ? ".png" : ".jpg";
            string fileName = safeId + extension;
            var texture = new Texture2D(2, 2);
            if (!texture.LoadImage(selection.Bytes, true))
            {
                UnityEngine.Object.Destroy(texture);
                throw new InvalidDataException("The selected file is not a readable image.");
            }
            if (texture.width > MaxImageDimension || texture.height > MaxImageDimension)
            {
                UnityEngine.Object.Destroy(texture);
                throw new InvalidDataException($"Images cannot exceed {MaxImageDimension} x {MaxImageDimension} pixels.");
            }

            Directory.CreateDirectory(_rootPath);
            string finalPath = Path.Combine(_rootPath, fileName);
            string temporaryPath = finalPath + ".tmp";
            File.WriteAllBytes(temporaryPath, selection.Bytes);
            transaction = new ImageSaveTransaction(image, temporaryPath, finalPath,
                ResolveRelativePath(image.relativePath));
            image.relativePath = Path.Combine("Images", fileName).Replace('\\', '/');
            image.contentType = selection.ContentType;
            image.width = texture.width;
            image.height = texture.height;
            UnityEngine.Object.Destroy(texture);
            error = null;
            return true;
        }
        catch (Exception exception)
        {
            error = exception.Message;
            return false;
        }
    }

    public Texture2D Load(BossImageDefinition image)
    {
        if (image == null || string.IsNullOrWhiteSpace(image.relativePath))
            return null;
        try
        {
            string allowedRoot = EnsureTrailingSeparator(Path.GetFullPath(Path.GetDirectoryName(_rootPath)));
            string fullPath = Path.GetFullPath(Path.Combine(allowedRoot, image.relativePath));
            if (!fullPath.StartsWith(allowedRoot, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
                return null;
            byte[] bytes = File.ReadAllBytes(fullPath);
            var texture = new Texture2D(2, 2);
            return texture.LoadImage(bytes, true) ? texture : null;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Could not load boss image: {exception.Message}");
            return null;
        }
    }

    private string ResolveRelativePath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return null;
        string allowedRoot = EnsureTrailingSeparator(Path.GetFullPath(Path.GetDirectoryName(_rootPath)));
        string path = Path.GetFullPath(Path.Combine(allowedRoot, relativePath));
        return path.StartsWith(allowedRoot, StringComparison.OrdinalIgnoreCase) ? path : null;
    }

    private static string SafeId(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || id != Path.GetFileName(id))
            throw new ArgumentException("Boss ID contains invalid path characters.", nameof(id));
        return id;
    }

    private static string EnsureTrailingSeparator(string path) =>
        path.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
            ? path
            : path + Path.DirectorySeparatorChar;

    public sealed class ImageSaveTransaction
    {
        private readonly BossImageDefinition _image;
        private readonly string _temporaryPath;
        private readonly string _finalPath;
        private readonly string _oldPath;
        private readonly string _backupPath;
        private readonly BossImageDefinition _oldImage;

        internal ImageSaveTransaction(BossImageDefinition image, string temporaryPath, string finalPath, string oldPath)
        {
            _image = image;
            _temporaryPath = temporaryPath;
            _finalPath = finalPath;
            _oldPath = oldPath;
            _backupPath = finalPath + ".bak";
            _oldImage = new BossImageDefinition
            {
                relativePath = image.relativePath,
                contentType = image.contentType,
                width = image.width,
                height = image.height
            };
        }

        public void Commit()
        {
            if (File.Exists(_backupPath))
                File.Delete(_backupPath);
            if (File.Exists(_finalPath))
                File.Move(_finalPath, _backupPath);
            File.Move(_temporaryPath, _finalPath);
        }

        public void Complete()
        {
            if (File.Exists(_backupPath))
                File.Delete(_backupPath);
            if (!string.IsNullOrEmpty(_oldPath) && _oldPath != _finalPath && File.Exists(_oldPath))
                File.Delete(_oldPath);
        }

        public void Rollback()
        {
            if (File.Exists(_temporaryPath))
                File.Delete(_temporaryPath);
            if (File.Exists(_finalPath))
                File.Delete(_finalPath);
            if (File.Exists(_backupPath))
                File.Move(_backupPath, _finalPath);
            _image.relativePath = _oldImage.relativePath;
            _image.contentType = _oldImage.contentType;
            _image.width = _oldImage.width;
            _image.height = _oldImage.height;
        }
    }
}