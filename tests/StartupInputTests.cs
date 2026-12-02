using System;
using CodexStartup;
class StartupInputTests {
 static int Main(){int failed=0;var launch=new StartupInputGate(true,false);
  if(launch.ShouldSkip(true,true,false)){Console.WriteLine("FAIL launching click must not skip");failed++;}
  if(launch.ShouldSkip(true,false,false)){Console.WriteLine("FAIL release must not skip");failed++;}
  if(!launch.ShouldSkip(true,true,false)){Console.WriteLine("FAIL a later click must skip");failed++;}
  var focus=new StartupInputGate(false,false);focus.ShouldSkip(false,true,false);
  if(focus.ShouldSkip(true,true,false)){Console.WriteLine("FAIL a held background click must not skip on focus");failed++;}
  var escape=new StartupInputGate(false,false);if(!escape.ShouldSkip(true,false,true)){Console.WriteLine("FAIL a new Escape press must skip");failed++;}
  if(failed==0)Console.WriteLine("PASS launching click, release, new click, focus and Escape");return failed==0?0:1;
 }
}
