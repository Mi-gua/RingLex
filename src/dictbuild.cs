// Build with the .NET Framework 4.8 compiler, /codepage:65001 /optimize+
// dictbuild.exe ecdict.csv words.bin
// ECDICT SHA256 D1ECBDF9EE2B920AFB6F430CA6B6BB9F559588CF0DFF86E04BD255F9390843CC
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.IO.Compression;
using System.Text.RegularExpressions;

internal static class BuildLexicon
{
    static readonly Dictionary<string, string> rows = new Dictionary<string, string>(StringComparer.Ordinal);
    static readonly Dictionary<string, string> aliases = new Dictionary<string, string>(StringComparer.Ordinal);
    static readonly HashSet<string> strong = new HashSet<string>(StringComparer.Ordinal);
    static readonly Regex allowed = new Regex(@"^[a-zA-Z][- a-zA-Z']{0,47}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    static readonly Regex spaces = new Regex(@"\s+", RegexOptions.Compiled);
    static readonly Regex parenthetic = new Regex(@"[（(][^()（）]*?的(?:过去|复数|现在|比较级|最高级|第三人称)[^()（）]*?[）)]", RegexOptions.Compiled);
    const int Block = 128;
    static string[] Parse(string s)
    {
        // ECDICT stores embedded line breaks as escaped \n.
        string[] row = new string[13];
        bool q = false;
        int n = 0;
        var cell = new StringBuilder();
        for (int j = 0; j < s.Length; ++j)
        {
            char c = s[j];
            if (c == '"')
            {
                if (q && j + 1 < s.Length && s[j + 1] == '"') { cell.Append('"'); ++j; }
                else q = !q;
            }
            else if (c == ',' && !q)
            {
                if (n >= row.Length - 1) return null;
                row[n++] = cell.ToString();
                cell.Clear();
            }
            else if (n == 0 || n == 1 || n == 3 || n >= 5 && n <= 10) cell.Append(c);
        }
        if (n != 12 || q) return null;
        row[12] = cell.ToString();
        return row;
    }

    static string Meaning(string raw)
    {
        var sense = new List<string>(4);
        string[] lines = raw.Replace("\\r", "").Split(new[] { "\\n" }, StringSplitOptions.RemoveEmptyEntries);
        foreach (string s in lines)
        {
            string cleaned = parenthetic.Replace(s.Trim(), "");
            cleaned = spaces.Replace(cleaned, " ").Replace(", ", "、").Replace("; ", "；").Replace("...", "…");
            if (cleaned.StartsWith("a. ")) cleaned = "adj. " + cleaned.Substring(3);
            if (cleaned.StartsWith("[网络]") && sense.Count > 0) continue;
            if (cleaned.StartsWith("[计] ") && sense.Count == 1 && sense[0].Contains(cleaned.Substring(4))) continue;
            if (cleaned.Length > 90) cleaned = cleaned.Substring(0, 89) + "…";
            if (cleaned.Length > 0 && !sense.Contains(cleaned)) sense.Add(cleaned);
            if (sense.Count >= 5) break;
        }
        return String.Join("\\n", sense);
    }

    static string Phonetic(string s)
    {
        s = s.Trim(' ', '/', '[', ']');
        if (s.Length > 60 || s.IndexOfAny(new[] { '\\', '\t', '\n' }) >= 0) return "";
        s = s.Replace("ә", "ə").Replace("є", "ɛ").Replace("^", "ɡ").Replace("g", "ɡ")
            .Replace(":", "ː").Replace("'", "ˈ").Replace(",", "ˌ").Replace("əː", "ɜː")
            .Replace("ai", "aɪ").Replace("au", "aʊ").Replace("ei", "eɪ").Replace("əu", "əʊ").Replace("ɒi","ɔɪ")
            .Replace("ɒː", "ɔː").Replace("iŋ", "ɪŋ").Replace("ɛə", "eə");
        if (s.StartsWith(".")) s = "ˌ" + s.Substring(1);
        return s;
    }

    static void Add(string[] row)
    {
        string word = row[0].Trim();
        if (!allowed.IsMatch(word) || word.EndsWith("'") || word.EndsWith("-")) return;
        string key = word.ToLowerInvariant();
        bool phrase = key.IndexOf(' ') >= 0;
        bool frequent = row[7].Length > 0 || row[5].Length > 0 || row[6].Length > 0 || row[8] != "0" || row[9] != "0";
        bool phonetic = row[1].Length > 0;
        string def = row[3].Trim();
        if (row[10].Length > 0)
        {
            foreach (string split in row[10].Split('/'))
            {
                if (split.Length < 3 || split[1] != ':') continue;
                string form = split.Substring(2).ToLowerInvariant().Trim();
                if (form == key || !allowed.IsMatch(form)) continue;
                if (split[0] == '0') aliases[key] = form;
                else if ("pd3isrt".IndexOf(split[0]) >= 0 && !aliases.ContainsKey(form)) aliases[form] = key;
            }
        }
        if (def.Length == 0) return;
        // Include core vocabulary, pronounced headwords, computing/maths terms and common phrases.
        bool technical = def.StartsWith("[计]") || def.StartsWith("[数]") || def.Contains("[物]") || def.StartsWith("[统]");
        if (!(frequent || technical || phonetic || phrase && !def.Contains("[") && !def.Contains("人名"))) return;
        bool preferred = frequent && phonetic;
        if (rows.ContainsKey(key) && (strong.Contains(key) || !preferred && key != word)) return;
        string meaning = Meaning(def);
        if (meaning.Length == 0) return;
        rows[key] = word + "\t" + Phonetic(row[1]) + "\t" + meaning;
        if (preferred) strong.Add(key);
    }

    static void Corrections()
    {
        foreach (string line in extra.Split(new[] {'\r','\n'}, StringSplitOptions.RemoveEmptyEntries))
        {
            string[] r = line.Split('|');
            string key = r[0].ToLowerInvariant();
            rows[key] = r[0] + "\t" + r[1] + "\t" + r[2];
            strong.Add(key);
            if (r.Length > 3)
                foreach (string alias in r[3].Split(',')) aliases[alias] = key;
        }
    }

    static void Save(string path)
    {
        var index = new List<KeyValuePair<string,int>>();
        var names = new List<string>(rows.Keys);
        names.Sort(StringComparer.Ordinal);
        using (BinaryWriter file = new BinaryWriter(File.Create(path)))
        {
            file.Write(0x3144584C);
            file.Write(0);
            for (int j = 0; j < names.Count; j += Block)
            {
                index.Add(new KeyValuePair<string,int>(names[j], (int)file.BaseStream.Position));
                var text = new StringBuilder();
                for (int i = j; i < Math.Min(j + Block, names.Count); ++i)
                {
                    string name = names[i];
                    text.Append(name).Append('\t').Append(rows[name]).Append('\n');
                }
                byte[] data = Encoding.UTF8.GetBytes(text.ToString());
                using (var zip = new DeflateStream(file.BaseStream, CompressionLevel.Optimal, true)) zip.Write(data, 0, data.Length);
            }
            int position = (int)file.BaseStream.Position;
            file.Write(index.Count);
            foreach (var pair in index) { file.Write(pair.Key); file.Write(pair.Value); }
            Console.WriteLine("Blocks {0}, bytes {1:#,0}, directory {2:#,0}", index.Count, file.BaseStream.Position, file.BaseStream.Position-position);
            file.BaseStream.Position = 4;
            file.Write(position);
        }
    }

    public static int Main(string[] args)
    {
        if (args.Length != 2) return 2;
        int count = 0;
        foreach (string s in File.ReadLines(args[0], Encoding.UTF8))
        {
            if (count++ == 0) continue;
            string[] cells = Parse(s);
            if (cells != null) Add(cells);
        }
        if (rows.Count < 20000) throw new InvalidDataException("Expected the full ECDICT CSV.");
        Corrections();
        int n = 0;
        var heads = new HashSet<string>(aliases.Values, StringComparer.Ordinal);
        foreach (var pair in aliases)
        {
            if (strong.Contains(pair.Key) || !rows.ContainsKey(pair.Value) || rows[pair.Value][0] == '=') continue;
            if (heads.Contains(pair.Key) && rows.ContainsKey(pair.Key)) continue;
            rows[pair.Key] = "=" + pair.Value;
            ++n;
        }
        int phrase = 0, ipa = 0;
        foreach (var pair in rows)
        {
            if (pair.Value[0] == '=') continue;
            if (pair.Key.Contains(" ")) ++phrase;
            if (!pair.Value.Contains("\t\t")) ++ipa;
        }
        Console.WriteLine("{0} rows, {1} headwords including {2} phrases, {3} transcriptions, {4} inflections", count-1, rows.Count-n, phrase, ipa, n);
        Save(args[1]);
        return 0;
    }

    static string extra = @"
a|ə|art. 一（个）；某一；每一
the|ðə|art. 这、那（特指）；元音前常读作 /ði/
I|aɪ|pron. 我
hello|həˈləʊ|int. 你好；喂；嗨
apple|ˈæpəl|n. 苹果；苹果树
orange|ˈɒrɪndʒ|n. 橙子；橙色\nadj. 橙色的
cat|kæt|n. 猫；猫科动物
dog|dɒɡ|n. 狗；犬\nv. 尾随；困扰
book|bʊk|n. 书；著作\nv. 预订；预约
research|rɪˈsɜːtʃ|n. 研究；调查\nv. 研究；探究
scientific|ˌsaɪənˈtɪfɪk|adj. 科学的；系统的
information|ˌɪnfəˈmeɪʃən|n. 信息；资料；消息
computer|kəmˈpjuːtə|n. 计算机；电脑
network|ˈnetwɜːk|n. 网络；网状系统；人际关系网\nv. 联网；建立联系
neural|ˈnjʊərəl|adj. 神经的；与神经系统有关的
knowledge|ˈnɒlɪdʒ|n. 知识；了解；见闻
language|ˈlæŋɡwɪdʒ|n. 语言；用语
translation|trænzˈleɪʃən|n. 翻译；译文；平移
pronunciation|prəˌnʌnsiˈeɪʃən|n. 发音；读音
English|ˈɪŋɡlɪʃ|n. 英语\nadj. 英语的；英格兰的
dictionary|ˈdɪkʃənəri|n. 词典；字典
test|test|n. 测验；试验；检验\nv. 测试；检测
lead|liːd|v. 带领；引导；导致\nn. 领先地位；线索；/led/ 铅
use|juːs|n. 使用；用途\nv. /juːz/ 使用；利用
read|riːd|v. 阅读；解读（过去式、过去分词读 /red/）
study|ˈstʌdi|n. 研究；学习；书房\nv. 研究；学习；仔细观察|studies
children|ˈtʃɪldrən|n. 儿童；孩子们（child 的复数）
women|ˈwɪmɪn|n. 女性；妇女（woman 的复数）
men|men|n. 成年男子；男人（man 的复数）
running|ˈrʌnɪŋ|n. 跑步；运行\nadj. 连续的；流动的\nv. 跑；运行（run 的现在分词）
evaluate|ɪˈvæljueɪt|v. 评价；评估；求值
evaluation|ɪˌvæljuˈeɪʃən|n. 评估；评价；求值
representation|ˌreprɪzenˈteɪʃən|n. 表示；表征；描述；代表
representation learning||表征学习
introduction|ˌɪntrəˈdʌkʃən|n. 引言；介绍；引入
abstract|ˈæbstrækt|n. 摘要\nadj. 抽象的\nv. /æbˈstrækt/ 提取；概括
conclusion|kənˈkluːʒən|n. 结论；结束
equation|ɪˈkweɪʒən|n. 方程；等式
derive|dɪˈraɪv|v. 推导出；获得；源于
observation|ˌɒbzəˈveɪʃən|n. 观察；观测值；评论
evidence|ˈevɪdəns|n. 证据；依据；迹象
demonstrate|ˈdemənstreɪt|v. 证明；展示；说明
comprehensive|ˌkɒmprɪˈhensɪv|adj. 全面的；综合的
capability|ˌkeɪpəˈbɪləti|n. 能力；性能；潜力
efficiency|ɪˈfɪʃənsi|n. 效率；效能
equivalent|ɪˈkwɪvələnt|adj. 等价的；相当的\nn. 对应物；等价物
interpretation|ɪnˌtɜːprɪˈteɪʃən|n. 解释；解读；口译
characteristic|ˌkærəktəˈrɪstɪk|n. 特征；特性\nadj. 典型的；特有的
possible|ˈpɒsəbəl|adj. 可能的；可行的
relevant|ˈreləvənt|adj. 相关的；切题的
probability|ˌprɒbəˈbɪləti|n. 概率；可能性
theory|ˈθɪəri|n. 理论；学说；看法
theoretical|ˌθɪəˈretɪkəl|adj. 理论的；假设的
classification|ˌklæsɪfɪˈkeɪʃən|n. 分类；类别
dimension|daɪˈmenʃən|n. 维度；尺寸；方面
quantitative|ˈkwɒntɪtətɪv|adj. 定量的；数量的
qualitative|ˈkwɒlɪtətɪv|adj. 定性的；性质的
literature|ˈlɪtrətʃə|n. 文献；文学；资料
literature review||文献综述
related work||相关工作；相关研究
random variable||随机变量
training data||训练数据
test set||测试集
validation set||验证集
training set||训练集
data augmentation||数据增强
backpropagation||反向传播|back propagation
vector space||向量空间
time complexity||时间复杂度
confusion matrix||混淆矩阵
few-shot learning||少样本学习
zero-shot learning||零样本学习
cross entropy||交叉熵
diffusion model||扩散模型|diffusion models
chain of thought||思维链
graph neural network||图神经网络|graph neural networks
batch normalization||批归一化
feature extraction||特征提取
principal component analysis||主成分分析
support vector machine||支持向量机
world|wɜːld|n. 世界；领域；世人
ring|rɪŋ|n. 戒指；环；铃声\nv. 响起；打电话；环绕
robust|rəʊˈbʌst|adj. 强健的；稳健的；鲁棒的
robustness|rəʊˈbʌstnəs|n. 鲁棒性；稳健性；健壮程度
robust optimization||鲁棒优化；稳健优化
robust performance||稳健的表现；鲁棒性能
algorithm|ˈælɡərɪðəm|n. 算法；计算步骤
hypothesis|haɪˈpɒθəsɪs|n. 假设；假说（复数 hypotheses）|hypotheses
hypothesize|haɪˈpɒθəsaɪz|v. 假设；提出假说|hypothesise
framework|ˈfreɪmwɜːk|n. 框架；体系；结构
attention|əˈtenʃən|n. 注意力；关注；照料
transformer|trænsˈfɔːmə|n. 变压器；改变者\n[计算机] Transformer，基于注意力机制的神经网络架构
convolution|ˌkɒnvəˈluːʃən|n. 卷积；盘旋；褶曲
embedding|ɪmˈbedɪŋ|n. 嵌入；嵌入表示；嵌入向量|embeddings
embed|ɪmˈbed|v. 嵌入；使扎根
generalize|ˈdʒenrəlaɪz|v. 概括；推广；泛化|generalise
generalization|ˌdʒenərəlaɪˈzeɪʃən|n. 泛化；概括；一般化|generalisation,generalizations
inductive|ɪnˈdʌktɪv|adj. 归纳的；感应的
bias|ˈbaɪəs|n. 偏见；偏差；偏置\nv. 使有偏见；使产生偏差
locality|ləʊˈkæləti|n. 局部性；地点；地区
convergence|kənˈvɜːdʒəns|n. 收敛；趋同；汇聚
converge|kənˈvɜːdʒ|v. 收敛；汇聚；趋于一致
variance|ˈveəriəns|n. 方差；差异；分歧
distribution|ˌdɪstrɪˈbjuːʃən|n. 分布；分配；分发
normalization|ˌnɔːməlaɪˈzeɪʃən|n. 归一化；规范化；正常化|normalisation
optimization|ˌɒptɪmaɪˈzeɪʃən|n. 优化；最优化|optimisation
inference|ˈɪnfərəns|n. 推断；推理；推论
estimate|ˈestɪmət|n. 估计；估计值\nv. /ˈestɪmeɪt/ 估算；评价
present|ˈprezənt|adj. 当前的；在场的\nn. 现在；礼物\nv. /prɪˈzent/ 提出；呈现；展示
record|ˈrekɔːd|n. 记录；纪录；唱片\nv. /rɪˈkɔːd/ 记录；录音
object|ˈɒbdʒɪkt|n. 物体；对象；目标\nv. /əbˈdʒekt/ 反对
significant|sɪɡˈnɪfɪkənt|adj. 显著的；重要的；有意义的
significance|sɪɡˈnɪfɪkəns|n. 显著性；重要性；意义
empirical|ɪmˈpɪrɪkəl|adj. 实证的；基于观察或经验的
architecture|ˈɑːkɪtektʃə|n. 架构；体系结构；建筑学
matrix|ˈmeɪtrɪks|n. 矩阵；基质；母体（复数 matrices）|matrices
analysis|əˈnæləsɪs|n. 分析；解析（复数 analyses）|analyses
result|rɪˈzʌlt|n. 结果；成果\nv. 导致；产生|results
model|ˈmɒdəl|n. 模型；模式；模特\nv. 建模；模拟；塑造|models
paper|ˈpeɪpə|n. 论文；纸；报纸；试卷|papers
propose|prəˈpəʊz|v. 提出；提议；计划；求婚|proposed
performance|pəˈfɔːməns|n. 性能；表现；演出；履行
parameter|pəˈræmɪtə|n. 参数；参量；限定范围|parameters
experiment|ɪkˈsperɪmənt|n. 实验；试验\nv. 做实验；尝试
theorem|ˈθɪərəm|n. 定理
approach|əˈprəʊtʃ|n. 方法；途径；接近\nv. 靠近；着手处理
method|ˈmeθəd|n. 方法；办法；条理
methodology|ˌmeθəˈdɒlədʒi|n. 方法论；研究方法
dataset|ˈdeɪtəset|n. 数据集|datasets,data set
feature|ˈfiːtʃə|n. 特征；特色；功能\nv. 以……为特色
token|ˈtəʊkən|n. 标记；令牌；词元；象征
tokenization|ˌtəʊkənaɪˈzeɪʃən|n. 词元化；分词|tokenisation
ablation|əˈbleɪʃən|n. 消融；切除；烧蚀
baseline|ˈbeɪslaɪn|n. 基线；比较基准
benchmark|ˈbentʃmɑːk|n. 基准；基准测试\nv. 以……为基准评估
novel|ˈnɒvəl|adj. 新颖的；新奇的\nn. 小说
accuracy|ˈækjərəsi|n. 准确性；准确率
precision|prɪˈsɪʒən|n. 精确度；精度；精确率
recall|rɪˈkɔːl|v. 回想；召回\nn. 记忆力；召回率
regression|rɪˈɡreʃən|n. 回归；退步
overfitting|ˌəʊvəˈfɪtɪŋ|n. 过拟合
underfitting|ˌʌndəˈfɪtɪŋ|n. 欠拟合
gradient|ˈɡreɪdiənt|n. 梯度；斜率；坡度
stochastic|stəˈkæstɪk|adj. 随机的
latent|ˈleɪtənt|adj. 潜在的；潜伏的；隐含的
prior|ˈpraɪə|adj. 先前的；优先的\nn. 先验分布
posterior|pɒˈstɪəriə|adj. 后验的；后部的\nn. 后验分布
entropy|ˈentrəpi|n. 熵；无序程度
learning|ˈlɜːnɪŋ|n. 学习；学问
attention mechanism||注意力机制
self-attention||自注意力机制
multi-head attention||多头注意力
gradient descent||梯度下降法
stochastic gradient descent||随机梯度下降法
inductive bias||归纳偏置；归纳偏好
neural network||神经网络|neural networks
convolutional neural network||卷积神经网络|convolutional neural networks
recurrent neural network||循环神经网络|recurrent neural networks
deep learning||深度学习
machine learning||机器学习
reinforcement learning||强化学习
supervised learning||监督学习
unsupervised learning||无监督学习
large language model||大语言模型|large language models
language model||语言模型|language models
natural language processing||自然语言处理
state of the art||当前最高水平；最先进的技术|state-of-the-art
artificial intelligence||人工智能
computer vision||计算机视觉
contrastive learning||对比学习
loss function||损失函数
objective function||目标函数
learning rate||学习率
hyperparameter||超参数|hyperparameters
fine-tuning||微调|fine tuning
pre-training||预训练|pretraining,pre training
pretrained||经过预训练的|pre-trained
ablation study||消融实验|ablation studies
cross validation||交叉验证
confidence interval||置信区间
statistical significance||统计显著性
statistically significant||具有统计显著性的
standard deviation||标准差
linear algebra||线性代数
linear regression||线性回归
sample size||样本量
probability distribution||概率分布
ground truth||真实值；真实标签
in terms of||就……而言；从……角度看
in contrast||相比之下
in particular||尤其；特别是
in other words||换句话说
on the other hand||另一方面
as a result||因此；结果
according to||根据；按照
with respect to||关于；相对于
due to||由于；因为
prior to||在……之前
";
}
