public class OreData
{
    public int ID { get; }
    public string Name { get; }
    public OreType Type { get; }
    public int Price { get; }
    public int FuelRecovery { get; }
    public string SpritePath { get; }

    /// <summary>SJY : 광물 데이터 생성자</summary>
    public OreData(int id, string name, OreType type, int price, int fuelRecovery, string spritePath)
    {
        ID = id;
        Name = name;
        Type = type;
        Price = price;
        FuelRecovery = fuelRecovery;
        SpritePath = spritePath;
    }
}
