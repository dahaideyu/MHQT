using System.Collections.Generic;
using System.Threading.Tasks;

namespace Aetherwing.Godot.Network
{
    /// <summary>每个后端模块一组静态封装，路径与服务端 Controller 一一对应。（从 Unity 版平移）</summary>
    public static class GameApi
    {
        // ── Account ──
        public static Task<ApiResponse<LoginResult>> Register(string username, string password) =>
            ApiClient.PostAsync<LoginResult>("/api/account/register", new { username, password });

        public static Task<ApiResponse<LoginResult>> Login(string username, string password) =>
            ApiClient.PostAsync<LoginResult>("/api/account/login", new { username, password });

        // ── Character ──
        public static Task<ApiResponse<CharacterSummary>> CreateCharacter(string name, string classId) =>
            ApiClient.PostAsync<CharacterSummary>("/api/character/create", new { name, classId });

        public static Task<ApiResponse<List<CharacterSummary>>> ListCharacters() =>
            ApiClient.GetAsync<List<CharacterSummary>>("/api/character/list");

        public static Task<ApiResponse<CharacterDetail>> SelectCharacter(int characterId) =>
            ApiClient.PostAsync<CharacterDetail>("/api/character/select", new { characterId });

        public static Task<ApiResponse<Stats>> AllocateStats(int characterId, int hp, int attack, int defense, int speed) =>
            ApiClient.PostAsync<Stats>("/api/character/allocate-stats", new { characterId, hp, attack, defense, speed });

        // ── Map ──
        public static Task<ApiResponse<object>> Move(int characterId, string mapId, float x, float y, float z) =>
            ApiClient.PostAsync<object>("/api/map/move", new { characterId, mapId, x, y, z });

        // ── Quest ──
        public static Task<ApiResponse<List<string>>> AvailableQuests(int characterId) =>
            ApiClient.GetAsync<List<string>>($"/api/quest/available?characterId={characterId}");

        public static Task<ApiResponse<List<QuestState>>> MyQuests(int characterId) =>
            ApiClient.GetAsync<List<QuestState>>($"/api/quest/mine?characterId={characterId}");

        public static Task<ApiResponse<QuestState>> AcceptQuest(int characterId, string questId) =>
            ApiClient.PostAsync<QuestState>("/api/quest/accept", new { characterId, questId });

        public static Task<ApiResponse<TurnInOutcome>> TurnInQuest(int characterId, string questId) =>
            ApiClient.PostAsync<TurnInOutcome>("/api/quest/turn-in", new { characterId, questId });

        // ── Battle ──
        public static Task<ApiResponse<BattleResult>> StartBattle(int characterId, string enemyGroupId) =>
            ApiClient.PostAsync<BattleResult>("/api/battle/start", new { characterId, enemyGroupId });

        /// <summary>交互式明雷战斗：创建逐回合指令会话。</summary>
        public static Task<ApiResponse<BattleSession>> StartBattleSession(int characterId, string enemyGroupId) =>
            ApiClient.PostAsync<BattleSession>("/api/battle/start-session", new { characterId, enemyGroupId });

        /// <summary>
        /// 交互式战斗指令。优先级：flee &gt; itemId &gt; auto &gt; skillId（null 为普攻）。
        /// </summary>
        public static Task<ApiResponse<BattleSegment>> BattleAct(
            int characterId, string battleId, bool auto, string skillId, string targetId,
            string itemId = null, bool flee = false) =>
            ApiClient.PostAsync<BattleSegment>("/api/battle/act",
                new { characterId, battleId, auto, skillId, targetId, itemId, flee });

        public static Task<ApiResponse<PetInfo>> CaptureBaby(int characterId, int captureId, bool accept) =>
            ApiClient.PostAsync<PetInfo>("/api/battle/capture", new { characterId, captureId, accept });

        // ── Encounter（暗雷）──
        public static Task<ApiResponse<EncounterStepOutcome>> EncounterStep(int characterId, float x, float z) =>
            ApiClient.PostAsync<EncounterStepOutcome>("/api/encounter/step", new { characterId, x, z });

        // ── Inventory ──
        public static Task<ApiResponse<List<InventoryItemInfo>>> GetInventory(int characterId) =>
            ApiClient.GetAsync<List<InventoryItemInfo>>($"/api/inventory?characterId={characterId}");

        public static Task<ApiResponse<UseItemOutcome>> UseItem(int characterId, int inventoryItemId) =>
            ApiClient.PostAsync<UseItemOutcome>("/api/inventory/use", new { characterId, inventoryItemId });

        public static Task<ApiResponse<bool>> DiscardItem(int characterId, int inventoryItemId, int quantity) =>
            ApiClient.PostAsync<bool>("/api/inventory/discard", new { characterId, inventoryItemId, quantity });

        // ── Pet ──
        public static Task<ApiResponse<List<PetInfo>>> ListPets(int characterId) =>
            ApiClient.GetAsync<List<PetInfo>>($"/api/pet/list?characterId={characterId}");

        public static Task<ApiResponse<bool>> SetActivePet(int characterId, int? petId) =>
            ApiClient.PostAsync<bool>("/api/pet/set-active", new { characterId, petId });

        public static Task<ApiResponse<bool>> RenamePet(int characterId, int petId, string nickname) =>
            ApiClient.PostAsync<bool>("/api/pet/rename", new { characterId, petId, nickname });

        public static Task<ApiResponse<PetInfo>> FeedPet(int characterId, int petId, int inventoryItemId) =>
            ApiClient.PostAsync<PetInfo>("/api/pet/feed", new { characterId, petId, inventoryItemId });

        public static Task<ApiResponse<PetInfo>> EvolvePet(int characterId, int petId) =>
            ApiClient.PostAsync<PetInfo>("/api/pet/evolve", new { characterId, petId });

        // ── Skill ──
        public static Task<ApiResponse<List<SkillState>>> MySkills(int characterId) =>
            ApiClient.GetAsync<List<SkillState>>($"/api/skill/mine?characterId={characterId}");

        public static Task<ApiResponse<SkillState>> LearnSkill(int characterId, string skillId) =>
            ApiClient.PostAsync<SkillState>("/api/skill/learn", new { characterId, skillId });

        public static Task<ApiResponse<SkillState>> UpgradeSkill(int characterId, string skillId) =>
            ApiClient.PostAsync<SkillState>("/api/skill/upgrade", new { characterId, skillId });

        // ── Dungeon ──
        public static Task<ApiResponse<DungeonInfo>> DungeonInfo(int characterId) =>
            ApiClient.GetAsync<DungeonInfo>($"/api/dungeon/info?characterId={characterId}");

        public static Task<ApiResponse<DungeonBattleOutcome>> DungeonChallenge(int characterId, string stageId) =>
            ApiClient.PostAsync<DungeonBattleOutcome>("/api/dungeon/challenge", new { characterId, stageId });

        public static Task<ApiResponse<DungeonSweepOutcome>> DungeonSweep(int characterId, string stageId) =>
            ApiClient.PostAsync<DungeonSweepOutcome>("/api/dungeon/sweep", new { characterId, stageId });

        // ── Morph ──
        public static Task<ApiResponse<MorphState>> MorphList(int characterId) =>
            ApiClient.GetAsync<MorphState>($"/api/morph/list?characterId={characterId}");

        public static Task<ApiResponse<bool>> RevertMorph(int characterId) =>
            ApiClient.PostAsync<bool>("/api/morph/revert", new { characterId, morphId = "" });

        // ── Fashion ──
        public static Task<ApiResponse<FashionList>> FashionList(int characterId) =>
            ApiClient.GetAsync<FashionList>($"/api/fashion/list?characterId={characterId}");

        public static Task<ApiResponse<FashionActionOutcome>> FashionEquip(int characterId, string fashionId) =>
            ApiClient.PostAsync<FashionActionOutcome>("/api/fashion/equip", new { characterId, fashionId });

        public static Task<ApiResponse<FashionActionOutcome>> FashionUnequip(int characterId) =>
            ApiClient.PostAsync<FashionActionOutcome>("/api/fashion/unequip", new { characterId });
    }
}
