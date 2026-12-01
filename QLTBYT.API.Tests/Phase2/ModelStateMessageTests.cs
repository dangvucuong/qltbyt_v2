using QLTBYT.API.Helpers;

namespace QLTBYT.API.Tests.Phase2;

public class ModelStateMessageTests
{
    [Fact]
    public void Required_Request_Field_Becomes_Vietnamese()
    {
        var text = ModelStateMessage.ToVietnamese("The request field is required.");
        Assert.Equal("Thiếu nội dung yêu cầu.", text);
    }

    [Fact]
    public void Invalid_Date_Json_Becomes_Vietnamese()
    {
        const string raw =
            "The JSON value could not be converted to System.DateTime. Path: $.inputDate | LineNumber: 0 | BytePositionInLine: 18.";
        Assert.Equal("Ngày không đúng định dạng.", ModelStateMessage.ToVietnamese(raw));
    }

    [Fact]
    public void Vietnamese_Validation_Message_Is_Kept()
    {
        const string raw = "Email không đúng định dạng.";
        Assert.Equal(raw, ModelStateMessage.ToVietnamese(raw));
    }
}
