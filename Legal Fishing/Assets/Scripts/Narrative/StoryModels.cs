// JsonUtility data structures matching Resources/Story/StoryData.json and Resources/Data/LawReferenceData.json.
using System;
using System.Collections.Generic;

namespace DermagaLestari
{
    [Serializable]
    public class StoryDatabase
    {
        public List<StoryNodeData> storyNodes = new List<StoryNodeData>();
        public List<RandomEventData> randomEvents = new List<RandomEventData>();
        public List<EndingData> endings = new List<EndingData>();
    }

    [Serializable]
    public class StoryNodeData
    {
        public string nodeId;
        public int day;
        public string trigger;
        public string requiredFlag;
        public string excludedFlag;
        public int minReputation;
        public int maxReputation = 100;
        public int minSuspicion;
        public bool requiresDebt;
        public List<StoryLineData> lines = new List<StoryLineData>();
        public List<StoryChoiceData> choices = new List<StoryChoiceData>();
        public string autoSetFlag;
    }

    [Serializable]
    public class StoryLineData
    {
        public string npcId;
        public string speaker;
        public string text;
    }

    [Serializable]
    public class StoryChoiceData
    {
        public string label;
        public string setFlag;
        public int reputationDelta;
        public int suspicionDelta;
        public int moneyDelta;
        public int debtDelta;
        public int ecoDelta;
        public int violationPointsDelta;
        public bool unlockBlackMarket;
        public string giveItemId;
        public string nextNodeId;
        public string adegan; // acted scene after the choice when it is not named like setFlag
        public bool illegalMoney; // dirty money: counted by the day 7 audit
    }

    [Serializable]
    public class RandomEventData
    {
        public string eventId;
        public int minDay;
        public int maxDay;
        public string title;
        public string description;
        public string acceptLabel;
        public string declineLabel;
        public int energyCost;
        public int fuelCost;
        public int moneyDelta;
        public int reputationDelta;
        public int ecoDelta;
        public int suspicionDelta;   // accepted offer → added to suspicion
        public int minEcoPercent;    // event only rolls at/above this EcoHealth (0 = any)
        public int minSuspicion;     // event only rolls at/above this suspicion (0 = any)
    }

    [Serializable]
    public class EndingData
    {
        public string id;
        public string title;
        public string subtitle;
        public bool isGood;
        public string body;
        public string callToAction;
    }

    [Serializable]
    public class LawReferenceDatabase
    {
        public List<LawReferenceEntry> laws = new List<LawReferenceEntry>();
    }

    [Serializable]
    public class LawReferenceEntry
    {
        public string lawId;
        public string title;
        public string shortTag;
        public string summary;
        public string realPenalty;
        public string gameEffect;
    }
}
