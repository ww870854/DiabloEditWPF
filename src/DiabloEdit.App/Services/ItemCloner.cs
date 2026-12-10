using System.Collections.Generic;
using D2Save.Core;

namespace DiabloEdit.App
{
    /// <summary>
    /// 物品深拷贝，对应原工程 CD2Item 的拷贝构造（C++ 值语义）。
    ///
    /// 原工程里 CD2Item 的数据成员全部是值类型或值容器（MayExist&lt;T&gt;、std::vector&lt;CD2Item&gt; 等），
    /// 所以 <c>CD2Item item(other)</c> 得到的是一个完全独立的新对象——物品页的“复制/粘贴”正是靠它
    /// 得到第二件互不影响的物品。
    ///
    /// 迁到 C# 后 CItemInfo / CExtItemInfo / CTypeSpecificInfo / CPropertyList 都是引用类型，
    /// 若照搬“把同一个对象再放进网格”的做法，复制件与原件会共用同一份坐标与属性数据：
    /// 落位时互相改写 iLocation/iColumn/iRow，保存时两件物品写到同一格甚至被游戏按重叠丢弃，
    /// 表现就是“复制出来的物品保存后进游戏完全没有”。这里逐层复制，恢复原工程的值语义。
    /// </summary>
    public static class ItemCloner
    {
        public static CD2Item Clone(CD2Item src)
        {
            if (src == null) return null;

            var dst = new CD2Item
            {
                DwVersion = src.DwVersion,
                Majic = src.Majic,
                Quest = src.Quest,
                Unknown01 = src.Unknown01,
                Identified = src.Identified,
                Unknown02 = src.Unknown02,
                Disabled = src.Disabled,
                Unknown10 = src.Unknown10,
                Socketed = src.Socketed,
                Unknown03 = src.Unknown03,
                IsNew = src.IsNew,
                BadEquipped = src.BadEquipped,
                Unknown04 = src.Unknown04,
                Ear = src.Ear,
                Newbie = src.Newbie,
                Unknown05 = src.Unknown05,
                Simple = src.Simple,
                Ethereal = src.Ethereal,
                Unknown06 = src.Unknown06,
                Personalized = src.Personalized,
                Unknown07 = src.Unknown07,
                RuneWord = src.RuneWord,
                Unknown08 = src.Unknown08,
                WVersion = src.WVersion,
                Unknown09 = src.Unknown09,
                Location = src.Location,
                Position = src.Position,
                Column = src.Column,
                Row = src.Row,
                StoredIn = src.StoredIn,
                // 物品元数据指向全局共享表，共享引用即可（对应原工程 pItemData 裸指针）
                ItemData = src.ItemData,
                EarData = CloneEar(src.EarData),
                ItemInfo = CloneItemInfo(src.ItemInfo),
                UnknownItem = src.UnknownItem != null ? new List<byte>(src.UnknownItem) : new List<byte>(),
                GemItems = new List<CD2Item>(),
            };

            if (src.GemItems != null)
                foreach (var gem in src.GemItems)
                    dst.GemItems.Add(Clone(gem));

            return dst;
        }

        private static CEar CloneEar(CEar s)
        {
            if (s == null) return null;
            return new CEar
            {
                EarClass = s.EarClass,
                EarLevel = s.EarLevel,
                EarName = s.EarName,
            };
        }

        private static CItemInfo CloneItemInfo(CItemInfo s)
        {
            if (s == null) return null;
            return new CItemInfo
            {
                TypeName = s.TypeName != null ? (byte[])s.TypeName.Clone() : new byte[4],
                ExtItemInfo = CloneExtItemInfo(s.ExtItemInfo),
                Gold = CloneGold(s.Gold),
                HasRand = s.HasRand,
                TimeStampFlag = s.TimeStampFlag != null ? (uint[])s.TimeStampFlag.Clone() : null,
                TypeSpecificInfo = CloneTypeSpecificInfo(s.TypeSpecificInfo),
                Pad = s.Pad,
            };
        }

        private static CExtItemInfo CloneExtItemInfo(CExtItemInfo s)
        {
            if (s == null) return null;
            return new CExtItemInfo
            {
                NGems = s.NGems,
                Guid = s.Guid,
                DropLevel = s.DropLevel,
                Quality = s.Quality,
                VarGfx = s.VarGfx,
                VarGfxIndex = s.VarGfxIndex,
                ClassFlag = s.ClassFlag,
                ClassValue = s.ClassValue,
                LoQual = s.LoQual,
                Charm = s.Charm,
                HiQual = s.HiQual,
                Prefix = s.Prefix,
                Suffix = s.Suffix,
                SetId = s.SetId,
                RareName = CloneLongName(s.RareName),
                UniId = s.UniId,
                CraftName = CloneLongName(s.CraftName),
                Rune = s.Rune,
                PersonName = s.PersonName != null ? (byte[])s.PersonName.Clone() : null,
                MonsterId = s.MonsterId,
                SpellId = s.SpellId,
            };
        }

        private static CLongName CloneLongName(CLongName s)
        {
            if (s == null) return null;
            return new CLongName
            {
                Name1 = s.Name1,
                Name2 = s.Name2,
                Pref1 = s.Pref1,
                Pref1Value = s.Pref1Value,
                Suff1 = s.Suff1,
                Suff1Value = s.Suff1Value,
                Pref2 = s.Pref2,
                Pref2Value = s.Pref2Value,
                Suff2 = s.Suff2,
                Suff2Value = s.Suff2Value,
                Pref3 = s.Pref3,
                Pref3Value = s.Pref3Value,
                Suff3 = s.Suff3,
                Suff3Value = s.Suff3Value,
            };
        }

        private static CGoldQuantity CloneGold(CGoldQuantity s)
        {
            if (s == null) return null;
            return new CGoldQuantity
            {
                NotGold = s.NotGold,
                Quantity = s.Quantity,
            };
        }

        private static CTypeSpecificInfo CloneTypeSpecificInfo(CTypeSpecificInfo s)
        {
            if (s == null) return null;

            var dst = new CTypeSpecificInfo
            {
                Defence = s.Defence,
                MaxDurability = s.MaxDurability,
                CurDur = s.CurDur,
                HasDurability = s.HasDurability,
                Socket = s.Socket,
                Quantity = s.Quantity,
                HasSetPropList = s.HasSetPropList != null ? (bool[])s.HasSetPropList.Clone() : System.Array.Empty<bool>(),
                PropertyList = ClonePropertyList(s.PropertyList),
                RuneWordPropertyList = ClonePropertyList(s.RuneWordPropertyList),
            };

            for (var i = 0; i < dst.SetProperty.Length; ++i)
                dst.SetProperty[i] = ClonePropertyList(s.SetProperty?[i]);

            return dst;
        }

        private static CPropertyList ClonePropertyList(CPropertyList s)
        {
            if (s == null) return null;
            var dst = new CPropertyList
            {
                EndFlag = s.EndFlag,
                DwVersion = s.DwVersion,
            };
            dst.Properties.AddRange(s.Properties);
            return dst;
        }
    }
}
