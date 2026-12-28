using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ComponentDB;
using ComponentIO;

namespace App
{
	/// <summary>
	/// [作成者 tanaka]
	/// 医会会費 管理用クラス
	/// </summary>
	public class AppKaihi
	{
		List<Kaihi> all_list;
		Dictionary<int, Kaihi> dics_id;
		Dictionary<int, Kaihi> dics_cd;

		/// <summary>
		/// 参照用のビュー
		/// </summary>
		public DBView DbView{get; private set;}

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public AppKaihi()
		{
			all_list = new List<Kaihi>();
			dics_id = new Dictionary<int, Kaihi>();
			dics_cd = new Dictionary<int, Kaihi>();
		}

		/// <summary>
		/// 初期化
		/// </summary>
		public void Init()
		{
			all_list.Clear();
			dics_id.Clear();
			dics_cd.Clear();

			// 参照用Viewの初期化
			DbView = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaihi).Copy());

			// テーブルカラム以外で必要な情報を追加 数値カラムの文字型,Enumの文言(検索用,表示用)など

			// 会費区分コード名称用のフィールド
			DbView.DataTable.Columns.Add(AppSTableCombo.Fld_TypeKaihiName, typeof(string));
			DbView.DataTable.Columns[AppSTableCombo.Fld_TypeKaihiName].SetOrdinal(0); // iサーチ項目はViewカラム順表示のようなので、追加項目を任意位置へ修正

			// 文字列コード
			//			DbView.DataTable.Columns.Add(AppSTableCombo.Fld_CoedString, typeof(string));
			//			DbView.DataTable.Columns[AppSTableCombo.Fld_CoedString].SetOrdinal(0);

			for (int i = 0 ; i < DbView.Count ; i++)
			{
				t_kaihi xrow = new t_kaihi(DbView[i]);

				// 追加行の値セット
				xrow.Row[AppSTableCombo.Fld_TypeKaihiName] = enumKbn.DTypeKaihi[(int)xrow.Kaihi_KaihiType];

				// 0埋めしたコード
				//xrow.Row[AppSTableCombo.Fld_CoedString] = xrow.CD_Kaihi.ToString().PadLeft(6, '0');

				Kaihi obj = new Kaihi(xrow);

				all_list.Add(obj);

				if (dics_id.ContainsKey(obj.ID) == false)
				{
					dics_id.Add(obj.ID, obj);
				}
				if (dics_cd.ContainsKey(obj.CD) == false)
				{
					dics_cd.Add(obj.CD, obj);
				}
			}
		}

		/// <summary>
		/// IDをキーに情報を取得します。
		/// </summary>
		/// <param name="id"></param>
		/// <returns></returns>
		public Kaihi Get(int id)
		{
			if (dics_id.ContainsKey(id) == true)
			{
				return dics_id[id];
			}

			return null;
		}

		/// <summary>
		/// コードをキーに情報を取得します。
		/// </summary>
		/// <param name="obj"></param>
		/// <returns></returns>
		public Kaihi GetCode(object obj)
		{
			int cd = Cast.Int(obj);
			if (dics_cd.ContainsKey(cd) == true)
			{
				return dics_cd[cd];
			}

			return null;
		}
	}

	/// <summary>
	/// 医会会費クラス
	/// </summary>
	public class Kaihi
	{
		/// <summary>ID</summary>
		public int ID
		{
			get; private set;
		}
		/// <summary>コード</summary>
		public int CD
		{
			get; private set;
		}
		/// <summary>会費区分名称</summary>
		public string TypeKaihiName
		{
			get; private set;
		}

		/// <summary>この会費の、テーブル t_kaihi の行</summary>
		public t_kaihi XRow
		{
			get; private set;
		}

		/// <summary>
		/// 会員情報と紐づくレコード情報
		/// </summary>
		public t_kaiin_kaihi LinkRow
		{
			get; private set;
		}

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public Kaihi(t_kaihi row, t_kaiin_kaihi lrow = null)
		{

			this.XRow = new t_kaihi(row.Row);

			this.ID = XRow.ID_Kaihi;
			this.CD = XRow.CD_Kaihi;
//			this.CodeString = Cast.String(XRow.Row[AppSTableCombo.Fld_CoedString]);
			this.TypeKaihiName = enumKbn.DTypeKaihi[(int)XRow.Kaihi_KaihiType];
			this.LinkRow = lrow;
		}

		/// <summary>
		/// 指定した日付から該当月を取得して月額金額を取得します。
		/// </summary>
		/// <param name="date">日付</param>
		/// <returns></returns>
		public decimal? GetCost(DateTime date)
		{
			return GetCost(date.Month);
		}

		/// <summary>
		/// 指定した月数（1～12）から月額金額を取得します。
		/// </summary>
		/// <param name="month"></param>
		/// <returns></returns>
		public decimal? GetCost(int month)
		{
			string fld = $"{t_kaihi.FKaihi_GetsugakuCost1.Substring(0, t_kaihi.FKaihi_GetsugakuCost1.Length-1)}{month}";

			if (XRow.Row.Table.Columns.Contains(fld))
			{
				return Cast.Decimal(XRow.Row[fld]);
			}
			else
			{
				return null;
			}
		}
	}
}
