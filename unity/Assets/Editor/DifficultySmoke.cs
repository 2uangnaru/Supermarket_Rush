using System.Collections;
using System.Reflection;
using UnityEngine.UI;
using SupermarketRush.Core;
using SupermarketRush.Mobile;
using SupermarketRush.Presentation;

namespace SupermarketRush.EditorTools
{
    // Play Mode checks of the difficulty contract on what the player actually sees: the Checkout basket type of every
    // map node and the gameplay Level Badge of the loaded level must both follow the official measured class
    // (meta.measured) of the catalog being played. Used by the production and the Balanced candidate smoke tests.
    static class DifficultySmoke
    {
        const BindingFlags Any=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        static object Field(object o,string name)=>o.GetType().GetField(name,Any).GetValue(o);
        static LevelDifficultyClass Measured(MobilePrototype app,Level l)
        {
            var meta=(CatalogMeta)Field(app,"catalogMeta");
            var m=meta?.For(l.id);
            return m!=null&&DifficultyContract.TryParse(m.measured,out var d)?d:(LevelDifficultyClass)(-1);
        }

        // Null when every visible basket matches; otherwise the first mismatch.
        public static string CheckMap(MobilePrototype app,out int checkedNodes)
        {
            checkedNodes=0;
            var catalog=(LevelCatalog)Field(app,"catalog");
            foreach(var node in (IEnumerable)Field(app,"mapNodes"))
            {
                int index=(int)Field(node,"Index");var basket=(LevelDifficulty)Field(node,"Difficulty");
                var level=catalog.levels[index];var expected=Measured(app,level);
                if((int)expected<0)return "L"+level.id+" has no measured class";
                if(basket!=DifficultyContract.CheckoutType(expected))return "Checkout basket of L"+level.id+" is "+basket+", measured "+expected;
                checkedNodes++;
            }
            return checkedNodes==0?"no Checkout basket on the map":null;
        }

        // Null when the gameplay badge shows the measured class of the loaded level; badge is the class it shows.
        public static string CheckBadge(MobilePrototype app,out LevelDifficultyClass badge)
        {
            var level=(Level)Field(app,"level");badge=LevelDifficultyResolver.Resolve(level);
            var expected=Measured(app,level);
            var image=(Image)Field(app,"levelBadgeImage");
            string shownId=image==null?null:image.GetComponent<VisualSlot>()?.Id;
            if(badge!=expected)return "badge class of L"+level.id+" is "+badge+", measured "+expected;
            if(shownId!=LevelDifficultyResolver.BadgeVisualId(expected))return "badge slot of L"+level.id+" is "+shownId+", expected "+LevelDifficultyResolver.BadgeVisualId(expected);
            if(level.GetDifficulty()!=DifficultyContract.CheckoutType(badge))return "L"+level.id+" badge "+badge+" and basket "+level.GetDifficulty()+" disagree";
            return null;
        }
    }
}
