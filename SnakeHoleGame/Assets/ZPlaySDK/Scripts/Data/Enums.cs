/*
    Enums.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

namespace ZPlaySDK.Data
{	
	internal enum AdType
	{
		Interstitial = 0,
		Rewarded = 1
	}//enum end

	public enum Orientation
	{
		Portrait  = 0,
		Landscape = 1
	}//enum end

	public enum RewardedAdPlacement
	{
		None,
		free_coins,
		ad_bolt,
		free_box,
		revive_emptyBolt,
		booster_shuffle,
		booster_undo,
		booster_bolt,
		multi_coins,
		refill_heart,
		refill_timer
	}//enum end

	public enum BannerColor
	{
		White = 0,
		Black = 1
	}//enum end

	public enum BannerPosition
	{
		TopLeft      = 0,
		TopCenter    = 1,
		TopRight     = 2,
		BottomLeft   = 3,
		BottomCenter = 4,
		BottomRight  = 5,
	}//enum end

	public enum MrecPosition
	{
		TopLeft      = 0,
		TopCenter    = 1,
		TopRight     = 2,
		Centered     = 3,
		CenterLeft   = 4,
		CenterRight	 = 5,
		BottomLeft   = 6,
		BottomCenter = 7,
		BottomRight  = 8
	}//enum end

}//namespace end