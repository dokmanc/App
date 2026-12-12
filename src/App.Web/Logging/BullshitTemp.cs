namespace App.Web.Logging
{
    public class BullshitTemp
    {
        public void Shit()
        {
            var x = BullshitTemp2.ReturnBullshittemp();
        }
        
    }

    public static class BullshitTemp2
    {
        /// <summary>Returns a new instance of <see cref="BullshitTemp"/> class</summary>
        /// <returns>A new <see cref="BullshitTemp"/></returns>
        public static BullshitTemp ReturnBullshittemp()
        {
            return new BullshitTemp();
        }
    }
}
