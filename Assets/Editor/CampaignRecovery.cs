using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor.Build;

namespace Gatekeeper.Editor
{
    // Read only the completed Windows acceptance session identified by its generated GUID.
    public static class CampaignRecovery
    {
        // Verify the previous Windows release's test shelf before replacing the QA build.
        public static void VerifyDeskBuild()
        {
            ReadWindowsRun();
            CampaignChecks.Run();
            PressArt.Checks();
        }

        public static void ReadWindowsRun()
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,"-saved-session");
            if(i<0 || !Guid.TryParse(args[i+1],out Guid session))throw new ArgumentException("-saved-session");
            string root=Path.Combine(Path.GetTempPath(),"FracturedRealm","Gatekeeper","GatekeeperTests",
                session.ToString("N"),"FourHundred",GatekeeperGame.EvanShelf);
            var file=File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"campaign.json"));
            var shelf=new SaveShelf(root,file);
            var player=new NarrativeManager(file);
            void Expect(bool ok,string test){if(!ok)throw new BuildFailedException(test);}
            Expect(shelf.Endings.Count==1,"Profile");
            Expect(Enumerable.Range(0,3).All(s=>shelf.Info(s).valid&&string.IsNullOrEmpty(shelf.Info(s).error)),"Primary slots");
            Expect(shelf.Info(3).valid && string.IsNullOrEmpty(shelf.Info(3).error),"Last manual slot");
            player.Restore(shelf.Load(3));
            Expect(player.Effects.Count==0,"No effects on manual restore");
            player.Restore(shelf.Load(1));
            Expect(player.Current.id=="A1_02_names_F002"&&player.Effects.Count==0,"Feedback");
            player.Advance();
            Expect(player.Current.id=="A1_02_names_F003"&&player.State.commits.Count(c=>c=="names")==1,"Receipt");
            player.Restore(shelf.Load(2));
            Expect(player.Reading&&player.OpenEntry.paper=="D27"&&player.State.leaf==1&&player.Effects.Count==0,"D27 page 2");
            player.ClosePaper(player.Epoch);
            Expect(player.Current.id=="A5_01_menu"&&player.GateMet,"Return");
            player.Restore(shelf.Load(0));
            Expect(player.Current.id=="A1_01_L001"&&player.State.endings.Count==1&&player.State.records.Count==0,"New game");
            Debug.Log("[V04] PASS cold Windows recovery in new Editor process, feedback, receipt, D27 page 2, profile and new game");
        }
    }
}
