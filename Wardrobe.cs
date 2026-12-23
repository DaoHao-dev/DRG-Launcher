using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
namespace ToSau {
internal static class Wardrobe {
    static Dictionary<Guid,Guid[]> suits=new Dictionary<Guid,Guid[]>(), paints=new Dictionary<Guid,Guid[]>();
    static Guid[] poses,tools;
    static void Check(bool b){Util.Require(b,"Cấu trúc bản lưu không tương thích. Đã giữ nguyên bản chính.");}
    static Guid One(BinaryReader r){return new Guid(r.ReadBytes(16));}
    static Guid[] Ids(BinaryReader r){
        int n=r.ReadInt32();Check(n>=0&&n<50000);
        var a=new Guid[n];for(int i=0;i<n;i++)a[i]=One(r);return a;
    }
    static Wardrobe(){
        using(var r=Util.Packed("wardrobe")){
            for(int i=0;i<4;i++)suits.Add(One(r),Ids(r));
            poses=Ids(r);tools=Ids(r);
            for(int j=r.ReadInt32();j>0;j--)paints.Add(One(r),Ids(r));
        }
    }
    static byte[] Join(params byte[][] parts){return parts.SelectMany(a=>a).ToArray();}
    static byte[] Number(int n){return BitConverter.GetBytes(n);}
    static byte[] Text(string t){return Join(Number(t.Length+1),Encoding.ASCII.GetBytes(t+"\0"));}
    static byte[] Prop(string n,string t){return Join(Text(n),Text(t+"Property"));}
    static int Find(byte[] a,byte[] pat,int from=0){
        for(int i=from;i<=a.Length-pat.Length;i++){
            if(a[i]!=pat[0])continue;
            int j=1;while(j<pat.Length&&a[i+j]==pat[j])j++;
            if(j==pat.Length)return i;
        }
        return -1;
    }
    static int After(byte[] a,byte[] pat,int start=0){int i=Find(a,pat,start);Check(i>=0);return i+pat.Length;}
    static int N(byte[] a,int i){return BitConverter.ToInt32(a,i);}
    static void Plus(byte[] a,int i,int n){Buffer.BlockCopy(Number(checked(N(a,i)+n)),0,a,i,4);}
    static byte[] Insert(byte[] a,int i,byte[] b,int remove=0){
        Check(i>=0&&remove>=0&&i+remove<=a.Length);
        var z=new byte[a.Length+b.Length-remove];
        Buffer.BlockCopy(a,0,z,0,i);
        Buffer.BlockCopy(b,0,z,i,b.Length);
        Buffer.BlockCopy(a,i+remove,z,i+b.Length,a.Length-i-remove);return z;
    }
    static byte[] Raw(IEnumerable<Guid> ids){return ids.SelectMany(v=>v.ToByteArray()).ToArray();}
    static void Match(BinaryReader r,byte[] b){Check(b.SequenceEqual(r.ReadBytes(b.Length)));}
    static Guid[] ReadSet(BinaryReader r){
        var size=r.ReadInt32();Match(r,Join(new byte[4],Text("StructProperty"),new byte[5]));
        var ids=Ids(r);Check(size==8+ids.Length*16);return ids;
    }
    static byte[] Set(string key,IEnumerable<Guid> input){
        var arr=input.Distinct().ToArray();
        return Join(Prop(key,"Set"),Number(8+16*arr.Length),new byte[4],Text("StructProperty"),new byte[5],Number(arr.Length),Raw(arr));
    }
    static byte[] Extra(byte[] a,int end,bool map){
        var tag=map?Prop("UnlockedItemSkins","Map"):Prop("UnlockedPickaxeParts","Set");
        int i=Find(a,tag);Check(i==-1||i>=end);
        int count=0;var groups=new Dictionary<Guid,Guid[]>();Guid[] pick=new Guid[0];
        if(i>=0){
            using(var r=new BinaryReader(new MemoryStream(a))){
                r.BaseStream.Position=i+tag.Length;
                if(map){
                    int len=r.ReadInt32();
                    Match(r,Join(new byte[4],Text("StructProperty"),Text("StructProperty"),new byte[1]));
                    long stop=len+r.BaseStream.Position;
                    Check(r.ReadInt32()==0);int n=r.ReadInt32();Check(n>=0&&n<4096);
                    for(int j=0;j<n;j++){
                        Guid id=One(r);Match(r,Prop("Skins","Set"));groups.Add(id,ReadSet(r));Match(r,Text("None"));
                    }
                    Check(r.BaseStream.Position==stop);
                } else pick=ReadSet(r);
                count=(int)r.BaseStream.Position-i;
            }
        }else i=end;
        if(!map)return Insert(a,i,Set("UnlockedPickaxeParts",pick.Concat(tools)),count);
        foreach(var item in paints){
            Guid[] old;
            groups[item.Key]=groups.TryGetValue(item.Key,out old)?old.Union(item.Value).ToArray():item.Value;
        }
        using(var ms=new MemoryStream()){
            using(var w=new BinaryWriter(ms)){
                w.Write(0);w.Write(groups.Count);
                foreach(var pair in groups){w.Write(pair.Key.ToByteArray());w.Write(Set("Skins",pair.Value));w.Write(Text("None"));}
            }
            return Insert(a,i,Join(tag,Number((int)ms.ToArray().Length),new byte[4],Text("StructProperty"),Text("StructProperty"),new byte[1],ms.ToArray()),count);
        }
    }
    static byte[] Merge(byte[] orig){
        Check(orig.Length<25000000&&Encoding.ASCII.GetString(orig,0,4)=="GVAS");
        var a=(byte[])orig.Clone();
        int arr=After(a,Prop("CharacterSaves","Array")),sub=After(a,Prop("CharacterSaves","Struct"),arr);
        int start=sub+8+Text("CharacterSave").Length+17, count=arr+8+Text("StructProperty").Length+1;
        Check(N(a,count)==5&&start+N(a,sub)==count+N(a,arr));
        foreach(var item in suits){
            int at=After(a,Join(Prop("SavegameID","Struct"),Number(16),new byte[4],Text("Guid"),new byte[17],item.Key.ToByteArray()),start);
            int limit=Find(a,Prop("SavegameID","Struct"),at);
            if(limit<0)limit=start+N(a,sub);
            foreach(bool pose in new[]{false,true}){
                string key=pose?"UnlockedVictoryPoses":"UnLockedVanityItemIDs";
                int b=After(a,Prop(pose?"VictoryPose":"Vanity","Struct"),at);
                int p=After(a,Prop(key,"Array"),b),q=After(a,Prop(key,"Struct"),p);
                int pos=q+8+Text("Guid").Length+17, num=p+8+Text("StructProperty").Length+1;
                int size=N(a,q);
                Check(size>=0&&size<1000000&&N(a,num)*16==size&&pos+size==num+N(a,p)&&pos+size<=limit);
                var have=new HashSet<Guid>();
                using(var r=new BinaryReader(new MemoryStream(a,pos,size))){
                    for(int j=0;j<size;j+=16)have.Add(One(r));
                }
                var add=Raw((pose?poses:item.Value).Where(id=>!have.Contains(id)));
                if(add.Length==0)continue;
                foreach(int idx in new[]{arr,sub,b,p,q})Plus(a,idx,add.Length);
                Plus(a,num,add.Length/16);
                a=Insert(a,pos+size,add);limit+=add.Length;
            }
        }
        int end=start+N(a,sub);
        Check(end==count+N(a,arr)&&Find(a,Text("None"),end-9)==end-9);
        a=Extra(a,end,false);
        return Extra(a,end,true);
    }
    public static byte[] Add(byte[] orig){
        var a=Merge(orig); Check(Merge(a).SequenceEqual(a));return a;
    }
}
}
