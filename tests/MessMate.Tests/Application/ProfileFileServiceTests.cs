using MessMate.Application.Common.Exceptions;
using MessMate.Application.Features.Files;
using MessMate.Application.Features.Messes;
using MessMate.Application.Features.Profiles;
using MessMate.Domain.Common;
using MessMate.Domain.Enums;
using MessMate.Tests.Application.Fakes;

namespace MessMate.Tests.Application;

public sealed class ProfileFileServiceTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4];
    private static readonly byte[] Pdf = "%PDF-1.7 hello"u8.ToArray();
    private static readonly byte[] Webp = "RIFF\0\0\0\0WEBPVP8 "u8.ToArray();
    private static readonly byte[] Exe = "MZ\x90\0 program"u8.ToArray();

    private readonly FixedTimeProvider _clock = new(new DateTime(2026, 12, 18, 9, 0, 0));
    private readonly FakeMessRepository _messes = new();
    private readonly FakeMemberProfileRepository _profiles = new();
    private readonly FakeMemberDocumentRepository _documents = new();
    private readonly FakeFileStore _store = new();
    private readonly MessService _messService;
    private readonly ProfileFileService _files;

    private readonly Guid _managerId = Guid.NewGuid();
    private readonly Guid _aliceId = Guid.NewGuid();
    private readonly Guid _bobId = Guid.NewGuid();
    private readonly Guid _outsiderId = Guid.NewGuid();
    private Guid _messId;
    private Guid _aliceMemberId;
    private Guid _bobMemberId;

    public ProfileFileServiceTests()
    {
        _messService = new MessService(_messes, _profiles, _clock);
        _files = new ProfileFileService(_profiles, _documents, _messes, _store, _clock);
    }

    private async Task SetUpAsync()
    {
        foreach (var (id, name) in new[] { (_managerId, "Manager"), (_aliceId, "Alice"), (_bobId, "Bob"), (_outsiderId, "Olive") })
        {
            await new ProfileService(_profiles).SubmitAsync(id, new SubmitProfileRequest(
                name, "01711111111", "Dhaka", "Guardian", "01722222222", "Emergency", "01733333333", "Dhaka University"));
        }

        var mess = await _messService.CreateAsync(_managerId, new CreateMessRequest("Green View Mess"));
        _messId = mess.MessId;
        _aliceMemberId = (await _messService.JoinAsync(_aliceId, new JoinMessRequest(mess.JoinCode!, 1))).MemberId;
        _bobMemberId = (await _messService.JoinAsync(_bobId, new JoinMessRequest(mess.JoinCode!, 1))).MemberId;
        await _messService.SetCoHostAsync(_managerId, _messId, _bobMemberId, new SetCoHostRequest(true));
    }

    private static FileUpload Upload(byte[] bytes, string name = "file.bin", long? length = null) =>
        new(name, length ?? bytes.Length, new MemoryStream(bytes));

    private static async Task<byte[]> ReadAllAsync(FileDownload download)
    {
        await using var content = download.Content;
        using var copy = new MemoryStream();
        await content.CopyToAsync(copy);
        return copy.ToArray();
    }

    // ------------------------------------------------------------------ Photo

    [Fact]
    public async Task Photo_IsSaved_AndANewOneReplacesTheOldFile()
    {
        await SetUpAsync();

        await _files.SetPhotoAsync(_aliceId, Upload(Png, "me.png"));
        await _files.SetPhotoAsync(_aliceId, Upload(Jpeg, "me.jpg"));

        var photo = await _files.GetMyPhotoAsync(_aliceId);
        Assert.Equal("image/jpeg", photo.ContentType);
        Assert.Equal(Jpeg, await ReadAllAsync(photo));
        Assert.Single(_store.Files);
    }

    [Fact]
    public async Task Photo_MustBeAPicture_UpTo5MB()
    {
        await SetUpAsync();

        await Assert.ThrowsAsync<DomainException>(() => _files.SetPhotoAsync(_aliceId, Upload(Pdf, "me.png")));
        await Assert.ThrowsAsync<DomainException>(() => _files.SetPhotoAsync(_aliceId, Upload(Exe, "me.jpg")));
        await Assert.ThrowsAsync<DomainException>(() => _files.SetPhotoAsync(_aliceId, Upload([], "me.png")));
        var tooBig = new byte[FileRules.MaxBytes + 1];
        Png.CopyTo(tooBig, 0);
        await Assert.ThrowsAsync<DomainException>(() => _files.SetPhotoAsync(_aliceId, Upload(tooBig, "big.png")));
        Assert.Empty(_store.Files);
    }

    [Fact]
    public async Task MemberPhoto_IsSeenByTheMess_NotByOutsiders_AndCanBeRemoved()
    {
        await SetUpAsync();
        await _files.SetPhotoAsync(_aliceId, Upload(Png));

        Assert.Equal(Png, await ReadAllAsync(await _files.GetMemberPhotoAsync(_bobId, _messId, _aliceMemberId)));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _files.GetMemberPhotoAsync(_outsiderId, _messId, _aliceMemberId));

        await _files.RemovePhotoAsync(_aliceId);
        await Assert.ThrowsAsync<NotFoundException>(() => _files.GetMyPhotoAsync(_aliceId));
        Assert.Empty(_store.Files);
    }

    // ------------------------------------------------------------------ Documents

    [Fact]
    public async Task Documents_PdfOrPicture_OnePerKind_ReplacedByANewUpload()
    {
        await SetUpAsync();

        await _files.UploadDocumentAsync(_aliceId, DocumentKind.Nid, Upload(Pdf, @"C:\scans\nid.pdf"));
        await _files.UploadDocumentAsync(_aliceId, DocumentKind.Passport, Upload(Jpeg, "passport.jpg"));
        var replaced = await _files.UploadDocumentAsync(_aliceId, DocumentKind.Nid, Upload(Png, "nid-new.png"));

        var list = await _files.ListMyDocumentsAsync(_aliceId);
        Assert.Equal([DocumentKind.Nid, DocumentKind.Passport], list.Select(d => d.Kind));
        Assert.Equal("nid-new.png", replaced.FileName);
        Assert.Equal("image/png", replaced.ContentType);
        Assert.Equal(2, _store.Files.Count);
        Assert.Equal(Png, await ReadAllAsync(await _files.GetMyDocumentAsync(_aliceId, DocumentKind.Nid)));
    }

    [Fact]
    public async Task Documents_OtherTypes_AreRejected()
    {
        await SetUpAsync();

        await Assert.ThrowsAsync<DomainException>(() => _files.UploadDocumentAsync(_aliceId, DocumentKind.Nid, Upload(Exe, "nid.pdf")));
        await Assert.ThrowsAsync<DomainException>(() => _files.UploadDocumentAsync(_aliceId, DocumentKind.Nid, Upload(Webp, "nid.webp")));
        await Assert.ThrowsAsync<DomainException>(() => _files.UploadDocumentAsync(_aliceId, (DocumentKind)9, Upload(Pdf)));
        Assert.Empty(_store.Files);
    }

    [Fact]
    public async Task Documents_AreSeenOnlyByTheOwnerAndTheManager_NotByCoHostsOrMembers()
    {
        await SetUpAsync();
        await _files.UploadDocumentAsync(_aliceId, DocumentKind.BirthCertificate, Upload(Pdf, "birth.pdf"));

        var managerView = await _files.ListMemberDocumentsAsync(_managerId, _messId, _aliceMemberId);
        Assert.Equal(DocumentKind.BirthCertificate, Assert.Single(managerView).Kind);
        var file = await _files.GetMemberDocumentAsync(_managerId, _messId, _aliceMemberId, DocumentKind.BirthCertificate);
        Assert.Equal("birth.pdf", file.FileName);
        Assert.Equal(Pdf, await ReadAllAsync(file));

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _files.ListMemberDocumentsAsync(_bobId, _messId, _aliceMemberId));
        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => _files.GetMemberDocumentAsync(_bobId, _messId, _aliceMemberId, DocumentKind.BirthCertificate));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _files.ListMemberDocumentsAsync(_outsiderId, _messId, _aliceMemberId));
    }

    [Fact]
    public async Task DeletingADocument_RemovesTheFile()
    {
        await SetUpAsync();
        await _files.UploadDocumentAsync(_aliceId, DocumentKind.Passport, Upload(Pdf));

        await _files.DeleteDocumentAsync(_aliceId, DocumentKind.Passport);

        Assert.Empty(await _files.ListMyDocumentsAsync(_aliceId));
        Assert.Empty(_store.Files);
        await Assert.ThrowsAsync<NotFoundException>(() => _files.GetMyDocumentAsync(_aliceId, DocumentKind.Passport));
    }
}
