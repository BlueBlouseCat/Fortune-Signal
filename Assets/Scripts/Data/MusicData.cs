using System;

[Serializable]
public class MusicData
{
    public bool isOpenBK = true;
    public bool isOpenSound = true;
    public float bkValue = 1f;
    public float soundValue = 1f;

    // 是否是第一次加载数据的标识
    public bool notFirst = false;
}
