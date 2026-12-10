using System.Text;

namespace Wildhaven.Localization
{
    /// <summary>
    /// Prepares logical-order Arabic for Unity 6.0's legacy text generator, which neither joins
    /// letters nor runs the bidi algorithm: with <c>LanguageDirection.RTL</c> it only wraps the
    /// text and then mirrors every line. So this class (1) replaces letters with their joined
    /// presentation forms and (2) pre-reverses left-to-right runs (Latin words, numbers) so the
    /// engine's mirroring puts them back the right way round. Pure C#, no Unity dependency.
    /// </summary>
    public static class ArabicShaper
    {
        // Joining class of U+0621..U+064A: N none, R joins the previous letter only, D joins both
        // sides, T tatweel, - unassigned. Presentation forms follow in the same order from U+FE80,
        // taking 1 (N), 2 (R: isolated, final) or 4 (D: isolated, final, initial, medial) slots.
        const string JoiningClasses="NRRRRDRDRDDDDDRRRRDDDDDDDD-----TDDDDDDDRRD";
        const char FirstLetter='\u0621',Lam='\u0644',LamAlefForms='\uFEF5';
        const string LamAlefPartners="\u0622\u0623\u0625\u0627";
        const string NumberSeparators=".,:/-";
        static readonly char[] IsolatedForms=BuildIsolatedForms();

        static char[] BuildIsolatedForms()
        {
            var forms=new char[JoiningClasses.Length];
            char next='\uFE80';
            for(int i=0;i<forms.Length;i++)
            {
                char type=JoiningClasses[i];
                if(type=='-'||type=='T')continue;
                forms[i]=next;
                next+=(char)(type=='N'?1:type=='R'?2:4);
            }
            return forms;
        }

        public static string Shape(string text)
        {
            if(string.IsNullOrEmpty(text))return text;
            var output=new StringBuilder(text.Length);
            int start=0;
            while(start<=text.Length)
            {
                int end=text.IndexOf('\n',start);
                if(end<0)end=text.Length;
                int lineStart=output.Length;
                JoinLetters(text,start,end,output);
                ReverseLeftToRightRuns(output,lineStart);
                if(end<text.Length)output.Append('\n');
                start=end+1;
            }
            return output.ToString();
        }

        static char JoiningClass(char c)
        {
            if(IsMark(c))return 'M';
            int index=c-FirstLetter;
            if(index<0||index>=JoiningClasses.Length)return 'N';
            char type=JoiningClasses[index];
            return type=='-'?'N':type;
        }
        static bool IsMark(char c){return (c>='\u064B'&&c<='\u065F')||c=='\u0670';}
        static bool IsRightToLeft(char c){return (c>='\u0590'&&c<='\u08FF')||(c>='\uFB1D'&&c<='\uFEFC');}
        static bool IsLatinLetter(char c){return c<'\u0590'&&char.IsLetter(c);}
        static bool IsDigit(char c){return c>='0'&&c<='9';}

        // True when the letter at index connects to the nearest letter before it (marks are skipped).
        static bool JoinsPrevious(string text,int index,int start)
        {
            char type=JoiningClass(text[index]);
            if(type!='R'&&type!='D'&&type!='T')return false;
            for(int i=index-1;i>=start;i--)
            {
                char previous=JoiningClass(text[i]);
                if(previous!='M')return previous=='D'||previous=='T';
            }
            return false;
        }
        static bool JoinsNext(string text,int index,int end)
        {
            char type=JoiningClass(text[index]);
            if(type!='D'&&type!='T')return false;
            for(int i=index+1;i<end;i++)
            {
                char next=JoiningClass(text[i]);
                if(next!='M')return next=='R'||next=='D'||next=='T';
            }
            return false;
        }

        static void JoinLetters(string text,int start,int end,StringBuilder output)
        {
            for(int i=start;i<end;i++)
            {
                char c=text[i],type=JoiningClass(c);
                if(type!='N'&&type!='R'&&type!='D'||IsolatedForms.Length<=c-FirstLetter||c<FirstLetter||IsolatedForms[c-FirstLetter]==0){output.Append(c);continue;}
                bool previous=JoinsPrevious(text,i,start);
                int partner=c==Lam&&i+1<end?LamAlefPartners.IndexOf(text[i+1]):-1;
                if(partner>=0)
                {
                    // Lam followed by alef is one mandatory ligature glyph.
                    output.Append((char)(LamAlefForms+partner*2+(previous?1:0)));i++;continue;
                }
                bool next=JoinsNext(text,i,end);
                int form=type=='D'?(previous&&next?3:next?2:previous?1:0):(type=='R'&&previous?1:0);
                output.Append((char)(IsolatedForms[c-FirstLetter]+form));
            }
        }

        // Simplified bidi for a right-to-left paragraph: Latin words (with the spaces and
        // punctuation between them, and digits that follow them) and standalone numbers read
        // left to right, so they are stored reversed to survive the engine mirroring the line.
        static void ReverseLeftToRightRuns(StringBuilder line,int start)
        {
            int end=line.Length;
            bool afterLatin=false;
            for(int i=start;i<end;i++)
            {
                char c=line[i];
                if(IsRightToLeft(c)){afterLatin=false;continue;}
                bool latin=IsLatinLetter(c)||(afterLatin&&IsDigit(c));
                // A sign directly in front of a number belongs to it: "+3" must not become "3+".
                bool signed=!latin&&(c=='+'||c=='-')&&i+1<end&&IsDigit(line[i+1]);
                if(!latin&&!signed&&!IsDigit(c))continue;
                int last=signed?i+1:i;
                for(int k=last+1;k<end&&!IsRightToLeft(line[k]);k++)
                {
                    char n=line[k];
                    if(latin){if(IsLatinLetter(n)||IsDigit(n))last=k;}
                    else if(IsDigit(n))last=k;
                    else if(IsLatinLetter(n)||!(k==last+1&&k+1<end&&IsDigit(line[k+1])&&NumberSeparators.IndexOf(n)>=0))break;
                }
                Reverse(line,i,last);
                afterLatin=latin;
                i=last;
            }
        }
        static void Reverse(StringBuilder text,int first,int last)
        {
            for(;first<last;first++,last--){char swap=text[first];text[first]=text[last];text[last]=swap;}
        }
    }
}
