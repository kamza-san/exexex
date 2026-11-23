using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class IslandSceneSetup
{
    [MenuItem("IslandSurvival/Setup Island Scene")]
    public static void SetupScene()
    {
        // 1. Items ScriptableObjects 생성
        if (!AssetDatabase.IsValidFolder("Assets/Items"))
        {
            AssetDatabase.CreateFolder("Assets", "Items");
        }

        // TestItem 스프라이트 로드
        Sprite testItemSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/TestItem.png");

        List<ItemData> allItems = new List<ItemData>();
        var itemTypes = (ItemType[])Enum.GetValues(typeof(ItemType));
        foreach (var type in itemTypes)
        {
            string assetPath = $"Assets/Items/{type}.asset";
            ItemData data = AssetDatabase.LoadAssetAtPath<ItemData>(assetPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<ItemData>();
                data.itemType = type;
                data.itemName = GetKoreanItemName(type);
                data.isStackable = (type == ItemType.Food || type == ItemType.Water);
                data.itemIcon = testItemSprite;
                AssetDatabase.CreateAsset(data, assetPath);
            }
            allItems.Add(data);
        }
        AssetDatabase.SaveAssets();

        // 2. Remove.png 스프라이트 로드
        Sprite removeSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/Remove.png");

        // 3. Choice1~Choice4에 Remove Image 자식 오브젝트 없으면 생성
        for (int i = 1; i <= 4; i++)
        {
            GameObject choiceObj = FindObjectEvenInactive($"Choice{i}");
            if (choiceObj != null)
            {
                Transform bg = choiceObj.transform.Find("Background");
                if (bg != null)
                {
                    Transform rem = bg.Find("Remove");
                    if (rem == null)
                    {
                        GameObject remObj = new GameObject("Remove", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                        remObj.transform.SetParent(bg, false);
                        RectTransform rt = remObj.GetComponent<RectTransform>();
                        rt.anchorMin = Vector2.zero;
                        rt.anchorMax = Vector2.one;
                        rt.sizeDelta = Vector2.zero;
                        rt.anchoredPosition = Vector2.zero;

                        Image img = remObj.GetComponent<Image>();
                        img.sprite = removeSprite;
                        img.color = Color.white;
                        img.raycastTarget = false;
                        remObj.SetActive(false);
                    }
                }
            }
        }

        // 4. GameManager, StateManager, EventManager 게임오브젝트 설정
        GameObject managersObj = FindObjectEvenInactive("GameManagers");
        if (managersObj == null)
        {
            managersObj = new GameObject("GameManagers");
        }

        StateManager stateMgr = managersObj.GetComponent<StateManager>();
        if (stateMgr == null) stateMgr = managersObj.AddComponent<StateManager>();
        stateMgr.itemDatabase = allItems;

        EventManager evtMgr = managersObj.GetComponent<EventManager>();
        if (evtMgr == null) evtMgr = managersObj.AddComponent<EventManager>();

        GameManager gameMgr = managersObj.GetComponent<GameManager>();
        if (gameMgr == null) gameMgr = managersObj.AddComponent<GameManager>();

        TMP_FontAsset koreanFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Fonts/BasicFont.asset");
        SetPrivateField(gameMgr, "customFont", koreanFont);

        // 5. GameManager 필드 연결
        // Day Text
        GameObject dayObj = FindObjectEvenInactive("Daypannel");
        if (dayObj != null)
        {
            SetPrivateField(gameMgr, "dayText", dayObj.GetComponent<TextMeshProUGUI>());
        }

        // Panels
        SetPrivateField(gameMgr, "reportPanel", FindObjectEvenInactive("Report"));
        SetPrivateField(gameMgr, "dividePanel", FindObjectEvenInactive("Divide"));
        SetPrivateField(gameMgr, "explorePanel", FindObjectEvenInactive("Explore"));
        SetPrivateField(gameMgr, "eventPanel", FindObjectEvenInactive("Event"));
        SetPrivateField(gameMgr, "logPanel", FindObjectEvenInactive("Log"));

        // Tab Buttons
        // ReportButton = "일기" -> ReportPanel
        GameObject repBtn = FindObjectEvenInactive("ReportButton");
        if (repBtn != null) SetPrivateField(gameMgr, "reportTabButton", repBtn.GetComponent<Button>());

        // Button (1) = "식량배분" -> DividePanel
        GameObject btn1 = FindObjectEvenInactive("Button (1)");
        if (btn1 != null) SetPrivateField(gameMgr, "divideTabButton", btn1.GetComponent<Button>());

        // Button (2) = "탐사진행" -> ExplorePanel
        GameObject btn2 = FindObjectEvenInactive("Button (2)");
        if (btn2 != null) SetPrivateField(gameMgr, "exploreTabButton", btn2.GetComponent<Button>());

        // Button (3) = "사건사고" -> EventPanel
        GameObject btn3 = FindObjectEvenInactive("Button (3)");
        if (btn3 != null) SetPrivateField(gameMgr, "eventTabButton", btn3.GetComponent<Button>());

        // 버튼들의 텍스트가 클릭(레이캐스트)을 가로막지 않도록 raycastTarget을 false로 설정
        foreach (var btnObj in new GameObject[] { repBtn, btn1, btn2, btn3 })
        {
            if (btnObj != null)
            {
                var tmps = btnObj.GetComponentsInChildren<TextMeshProUGUI>(true);
                foreach (var t in tmps) t.raycastTarget = false;
            }
        }

        // 버튼들의 형제 순서(Sibling Index)를 가장 뒤로 올려서 패널에 가려지지 않게 처리
        Transform backTransform = FindObjectEvenInactive("Back")?.transform;
        if (backTransform != null)
        {
            repBtn?.transform.SetAsLastSibling();
            btn1?.transform.SetAsLastSibling();
            btn2?.transform.SetAsLastSibling();
            btn3?.transform.SetAsLastSibling();
        }

        // Event UI
        GameObject evtObj = FindObjectEvenInactive("Event");
        if (evtObj != null)
        {
            var tmp = evtObj.GetComponentInChildren<TextMeshProUGUI>(true);
            SetPrivateField(gameMgr, "eventDescText", tmp);
        }

        Toggle[] choiceToggles = new Toggle[4];
        for (int i = 0; i < 4; i++)
        {
            GameObject cObj = FindObjectEvenInactive($"Choice{i + 1}");
            if (cObj != null) choiceToggles[i] = cObj.GetComponent<Toggle>();
        }
        SetPrivateField(gameMgr, "choiceToggles", choiceToggles);

        // Divide UI (Survivor Slots)
        string[] survivorNames = new string[] { "Ethan", "Oliver", "Emma", "Elena" };
        List<SurvivorSlotUI> slotList = new List<SurvivorSlotUI>();

        foreach (var sname in survivorNames)
        {
            GameObject slotObj = FindObjectEvenInactive(sname);
            if (slotObj != null)
            {
                SurvivorSlotUI slotUI = slotObj.GetComponent<SurvivorSlotUI>();
                if (slotUI == null) slotUI = slotObj.AddComponent<SurvivorSlotUI>();

                SetPrivateField(slotUI, "survivorName", sname);

                Transform foodTrans = slotObj.transform.Find("Food");
                if (foodTrans != null) SetPrivateField(slotUI, "foodToggle", foodTrans.GetComponent<Toggle>());

                Transform waterTrans = slotObj.transform.Find("Water");
                if (waterTrans != null) SetPrivateField(slotUI, "waterToggle", waterTrans.GetComponent<Toggle>());

                Transform charTrans = slotObj.transform.Find("Character");
                if (charTrans != null) SetPrivateField(slotUI, "characterImage", charTrans.GetComponent<Image>());

                Transform remTrans = slotObj.transform.Find("Remove");
                if (remTrans != null) SetPrivateField(slotUI, "removeOverlayImage", remTrans.GetComponent<Image>());

                slotList.Add(slotUI);
            }
        }
        SetPrivateField(gameMgr, "survivorSlots", slotList.ToArray());

        // 초기 시작 물자 (테스트용 도구 지급)
        List<ItemType> initialTools = new List<ItemType>
        {
            ItemType.SwissArmyKnife,
            ItemType.Harmonica,
            ItemType.FirstAidKit
        };
        SetPrivateField(stateMgr, "ownedNonStackableItems", initialTools);
        SetPrivateField(stateMgr, "foodCount", 4);
        SetPrivateField(stateMgr, "waterCount", 4);

        EditorUtility.SetDirty(managersObj);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        Debug.Log("Island Scene Setup Completed Successfully!");
    }

    private static GameObject FindObjectEvenInactive(string name)
    {
        var allObjs = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (var obj in allObjs)
        {
            if (obj.name == name && !EditorUtility.IsPersistent(obj) && obj.scene.isLoaded)
            {
                return obj;
            }
        }
        return null;
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        if (field != null)
        {
            field.SetValue(target, value);
        }
    }

    private static string GetKoreanItemName(ItemType type)
    {
        switch (type)
        {
            case ItemType.Food: return "음식";
            case ItemType.Water: return "식수";
            case ItemType.SwissArmyKnife: return "맥가이버칼";
            case ItemType.Harmonica: return "하모니카";
            case ItemType.Tube: return "튜브";
            case ItemType.Chessboard: return "체스판";
            case ItemType.Umbrella: return "우산";
            case ItemType.FirstAidKit: return "구급상자";
            case ItemType.SurvivalComic: return "무인도에서 살아남기";
            case ItemType.RubberDuck: return "고무 오리";
            case ItemType.DuctTape: return "덕트테이프";
            case ItemType.Megaphone: return "확성기";
            case ItemType.Flashlight: return "손전등";
            case ItemType.Gloves: return "장갑";
            case ItemType.FryingPan: return "후라이팬";
            case ItemType.MagnifyingGlass: return "돋보기";
            case ItemType.BackScratcher: return "효자손";
            default: return type.ToString();
        }
    }
}
