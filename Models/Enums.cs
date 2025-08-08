namespace InventoryApp.Models
{
    public enum FieldType
    {
        SingleLineText,
        MultiLineText,
        Number,
        Document,
        Boolean,
        SelectFromList
    }

    public enum CustomIdElementType
    {
        FixedText,
        Random20Bit,
        Random32Bit,
        Random6Digit,
        Random9Digit,
        Guid,
        DateTime,
        Sequence
    }
}
