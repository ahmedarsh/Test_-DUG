[System.Serializable]
    public class TenjinWrapper
    {
        public string ad_unit_id;
        public string network_name;
        public double revenue;
        public string placement;
        public string network_placement;
        public string country;

        public TenjinWrapper(System.Collections.Generic.Dictionary<string, object> dict)
        {
            ad_unit_id = dict["ad_unit_id"].ToString();
            network_name = dict["network_name"].ToString();
            revenue = System.Convert.ToDouble(dict["revenue"]);
            placement = dict["placement"].ToString();
            network_placement = dict["network_placement"].ToString();
            country = dict["country"].ToString();
        }
    }