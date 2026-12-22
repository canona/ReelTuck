using ReelTuck.Core;

namespace ReelTuck.Core.Tests;

public class FileNameSanitizerTests
{
    [Fact]
    public void Cleans_Facebook_Title_Keeps_Vietnamese_Id_And_Extension()
    {
        var name = "634K views · 6.2K reactions ｜ Nghe mà thấm 😢😢 lời mẹ dặn ❤️ [1234567890].mp4";
        Assert.Equal("634K views · 6.2K reactions - Nghe mà thấm lời mẹ dặn [1234567890].mp4",
            FileNameSanitizer.CleanFileName(name));
    }

    [Theory]
    [InlineData("Phần 1: Mở đầu", "Phần 1 - Mở đầu")]
    [InlineData("Phần 1： Mở đầu", "Phần 1 - Mở đầu")]
    [InlineData("A ｜ B | C", "A - B - C")]
    [InlineData("Tại sao? Vì *sao* <thế>", "Tại sao Vì sao thế")]
    [InlineData("Nói \"không\"", "Nói 'không'")]
    [InlineData("👨‍👩‍👧 Gia đình 🇻🇳 Việt Nam", "Gia đình Việt Nam")]
    [InlineData("   ...Tên lạ...   ", "Tên lạ")]
    [InlineData("Line1\r\nLine2\tTab", "Line1 Line2 Tab")]
    [InlineData("K-pop 30°C", "K-pop 30°C")]
    [InlineData("A ⧸ B", "A - B")]
    public void CleanTitle(string input, string expected) => Assert.Equal(expected, FileNameSanitizer.CleanTitle(input));

    [Fact]
    public void Decomposed_Vietnamese_Is_Normalized()
    {
        var decomposed = "Tiếng Việt".Normalize(System.Text.NormalizationForm.FormD);
        Assert.Equal("Tiếng Việt", FileNameSanitizer.CleanTitle(decomposed));
    }

    [Fact]
    public void Long_Title_Is_Truncated_But_Keeps_Id_And_Extension()
    {
        var title = string.Concat(Enumerable.Repeat("Một tiêu đề rất dài 😀 ", 30));
        var result = FileNameSanitizer.CleanFileName(title + " [abcDEF_123].mp4", 100);
        Assert.True(result.Length <= 100, $"len={result.Length}");
        Assert.EndsWith(" [abcDEF_123].mp4", result);
        Assert.StartsWith("Một tiêu đề rất dài", result);
        Assert.DoesNotContain("😀", result);
        Assert.False(char.IsWhiteSpace(result[result.IndexOf(" [abcDEF_123]", StringComparison.Ordinal) - 1]));
    }

    [Fact]
    public void Truncate_Does_Not_Split_Surrogate_Pairs()
    {
        var s = FileNameSanitizer.Truncate("ab😀😀😀", 4);
        Assert.Equal("ab😀", s);
    }

    [Theory]
    [InlineData("CON.mp4", "_CON.mp4")]
    [InlineData("nul", "_nul")]
    [InlineData("😀😀.mp4", "video.mp4")]
    [InlineData("😀 [xyz].mp4", "video [xyz].mp4")]
    public void Reserved_And_Empty_Names(string input, string expected) =>
        Assert.Equal(expected, FileNameSanitizer.CleanFileName(input));

    [Fact]
    public void Clean_Name_Is_Valid_Windows_File_Name()
    {
        var result = FileNameSanitizer.CleanFileName("a<b>c:d\"e/f\\g|h?i*j [id].mp4");
        Assert.DoesNotContain(result, c => Path.GetInvalidFileNameChars().Contains(c));
        Assert.EndsWith(" [id].mp4", result);
    }

    [Theory]
    [InlineData(@"C:\Down\Nghe mà thấm 😢 [dQw4w9WgXcQ].f137.mp4", "Nghe mà thấm 😢")]
    [InlineData(@"C:\Down\Bài hát [abc].mp3", "Bài hát")]
    [InlineData("\"C:\\Down\\Video hay [x1].mp4\"", "Video hay")]
    [InlineData(@"C:\Down\Không có id.mp4", "Không có id")]
    public void TitleFromFileName(string path, string expected) =>
        Assert.Equal(expected, FileNameSanitizer.TitleFromFileName(path));

    [Fact]
    public void Title_Budget_Shrinks_For_Deep_Folders()
    {
        Assert.Equal(150, FileNameSanitizer.TitleByteBudget(@"C:\Users\A\Downloads"));
        var deep = @"C:\" + new string('x', 180);
        var budget = FileNameSanitizer.TitleByteBudget(deep);
        Assert.InRange(budget, 30, 40);
        Assert.True(deep.Length + 1 + budget + 34 <= 250 || budget == 30);
    }
}
