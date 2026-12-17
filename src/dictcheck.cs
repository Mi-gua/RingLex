using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Text;
using System.Diagnostics;
using System.Threading.Tasks;
using Ring;
class Check
{
    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        var sw = Stopwatch.StartNew();
        Entry r = Lexicon.Lookup("ROBUST");
        Console.WriteLine("Cold: " + sw.Elapsed.TotalMilliseconds);
        string[] words = "hypothesis,hypotheses,robust,robustness,performance,optimization,translation,information,algorithm,Hello.,attention mechanism,gradient descent,deep learning,state-of-the-art,using,proposed,studies,framework,focus,learning,networks,converging,evaluated,adopt,desk,cats,rings,between,love,apple,hello,world,analysis,analyses,algorithms,matrices,gaussian,children,teeth,geese,men,women,brought,running,saw,better,faster,walked,parameters,results,embeddings,networks,scientific,lead,lives,read,test,ring,abacus,artificial intelligence,a,zoo,bird’s,unknown_word_test".Split(',');
        foreach (string w in words)
        {
            var match = Lexicon.Lookup(w);
            Console.WriteLine("{0}: {1}", w, match == null ? "missing" : match.Word + " [" + match.Phonetic + "] " + match.Meaning.Split('\n')[0]);
        }
        sw.Restart();
        Parallel.For(0,500,i=> {if (Lexicon.Lookup(words[i%15]) == null) throw new Exception("Missing word");});
        Console.WriteLine("500 queries: {0:#,0} ms", sw.Elapsed.TotalMilliseconds);
        var keys = new HashSet<string>();
        var links = new HashSet<string>();
        using (var reader = new BinaryReader(File.OpenRead("words.bin")))
        {
            if (reader.ReadInt32() != 0x3144584C) throw new Exception("Magic");
            int size = reader.ReadInt32();
            reader.BaseStream.Position = size;
            int n = reader.ReadInt32();
            int[] ptr = new int[n+1];
            string[] first = new string[n];
            for (int i=0; i<n; i++) {first[i] = reader.ReadString(); ptr[i] = reader.ReadInt32();}
            ptr[n]=size;
            string last = "";
            for (int i=0; i<n; i++)
            {
                reader.BaseStream.Position = ptr[i];
                using(var raw = new MemoryStream(reader.ReadBytes(ptr[i+1]-ptr[i])))
                using(var zip = new DeflateStream(raw,CompressionMode.Decompress))
                using(var sr = new StreamReader(zip))
                {
                    int j=0;
                    string line;
                    while((line=sr.ReadLine())!=null)
                    {
                        var item=line.Split('\t');
                        if(j++==0 && item[0]!=first[i]) throw new Exception("First key");
                        if(String.CompareOrdinal(last,item[0])>=0) throw new Exception("Order");
                        last=item[0];
                        if(item.Length==2 && item[1].StartsWith("=")) links.Add(item[1].Substring(1));
                        else if(item.Length==4 && item[1]!="" && item[3]!="") keys.Add(item[0]);
                        else throw new Exception("Format: "+line);
                    }
                }
            }
        }
        links.ExceptWith(keys);
        Console.WriteLine("Headwords: {0}, broken references: {1}", keys.Count, links.Count);
        if (links.Count > 0) throw new Exception("Broken references!");
    }
}
