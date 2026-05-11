using UnityEngine.UI;

public class ManualPanel : BasePanel<ManualPanel>
{
    public Button btnClose;

    void Start()
    {
        RegisterEvents();

        HideMe();
    }

    private void RegisterEvents()
    {
        if(btnClose != null)
        {
            btnClose.onClick.AddListener(() =>
            {
                HideMe();
            });
        }
    }
}
