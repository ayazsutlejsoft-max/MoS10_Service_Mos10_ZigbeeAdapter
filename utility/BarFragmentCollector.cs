using DocumentFormat.OpenXml.EMMA;
using DocumentFormat.OpenXml.Math;
using DocumentFormat.OpenXml.Office2010.PowerPoint;
using DocumentFormat.OpenXml.Spreadsheet;
using FlexiBarStub4.flexibar.mesgs;
using Newtonsoft.Json;
using NTPS5.BsnsOps.Model;
using NTPS5.BsnsOps.Model.Events;
using Org.BouncyCastle.Math.EC.Endo;
using S5NTP.ErrorPublisher;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using static iText.StyledXmlParser.Jsoup.Select.Evaluator;

namespace FlexiBarStub4.utility
{
    public class BarFragmentCollector
    {
        private static volatile BarFragmentCollector MySingleton = null; //Singleton version of myself;
        private static readonly object mutex = new object();
        public static BarFragmentCollector getBarFragmentCollector()
        {
            if (MySingleton == null)
            {
                lock (mutex)
                {
                    MySingleton = new BarFragmentCollector();
                }
            }
            return MySingleton;
        }

        //Barid, SeqN, Fragments
        private ConcurrentDictionary<string, FragmentCollection?> DictnryFrgMentclctns = new();

        /// <summary>
        /// SMR - 03/11/2025
        /// This method retrieves, validates, orders, and merges Zigbee fragments from a thread-safe dictionary (DictnryFrgMentclctns), ensuring the fragments are in order before processing them.
        /// Functionality Breakdown:
        /// 1. Retrieve Fragment Collection (FragmentCollection)
        ///     Uses TryGetValue(pBarId, out FragmentCollection filtrCollctor) to check if pBarId exists in the dictionary.
        ///     If it exists, retrieves the corresponding FragmentCollection.
        /// 2. Fetch the List of Fragments for a Specific Sequence Number (SeqN)
        ///     Calls filtrCollctor.GetFragmentsByKey(SeqN) to get a list of fragments associated with SeqN.
        /// 3. Reorder Fragments If Not Initially Ordered
        ///     If the initial order check fails, the list is sorted.
        /// 4. Check If Fragments Are in Order
        ///     Uses LINQ to verify if all fragment IDs follow a 1-based sequence
        ///     This ensures the fragments are consecutive and start from 1.
        /// 5. Merge Byte Arrays If the Fragments Are in Order
        ///     If FrgmntPerSeqn.Count == FrgmntPerSeqn.Last().getMyFragmentCount(), it means all fragments are present.
        ///     It orders fragments by getMyFragmentId() and merges their byte[] content into a single byte[]
        /// 6. Write to Log File
        ///     Logs fragment details asynchronously.
        /// </summary>
        /// <param name="pBarId"></param>
        /// <param name="SeqN"></param>
        /// <returns></returns>
        public sbyte[]? GetCollectedRefillEvents(string pBarId, int SeqN)
        {
            sbyte[] totalBytes = null;
            //int counter = 1;

            try
            {
                if (DictnryFrgMentclctns.TryGetValue(pBarId, out FragmentCollection filtrCollctor)) //get the nested fragmentCollector from main concurrentdictionary
                {
                    List<ZigbeeFragmentWrapper> FrgmntPerSeqn = filtrCollctor.GetFragmentsByKey(SeqN); //get the List of fragments for the same seqn

                    FrgmntPerSeqn = FrgmntPerSeqn.OrderBy(o => o.getMyFragmentId()).ToList();//order the fragements by fragmentID

                    bool frgmntInOrdr = FrgmntPerSeqn.Select((obj, i) => obj.getMyFragmentId() == i + 1).All(x => x); //Check if list contains all objects in order(1 - based index)

                    //Extract byte[] and merge into a single byte[]
                    if (frgmntInOrdr)
                    {
                        if (FrgmntPerSeqn.Count == FrgmntPerSeqn.Last().getMyFragmentCount())
                        {
                            totalBytes = FrgmntPerSeqn.OrderBy(obj => obj.getMyFragmentId()) // Ensure order
                                           .SelectMany(obj => obj.getMyGIPFragment()) // Extract and flatten byte[]
                                           .ToArray();
                            Helper.WriteToFileAsync($"{DateTime.Now}: Fragment details added to the collection for barid {pBarId} and fragments with Seqn  {SeqN} :  {String.Join(" ", FrgmntPerSeqn.Select(s => $"Bar ID: {s.getMyBarId()}, SeqN: {s.getSeqN()}, FragmentID: {s.getMyFragmentId()}, Fragment Count: {s.getMyFragmentCount()}, Fragment Length: {s.getMyGIPFragment().Length} " ))}", $"{appConfigParams.UDPPath}{pBarId}.txt").ConfigureAwait(false);
                        }
                    }
                }
            }
            catch(Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error -GetCollectedRefillEvents", ex.GetType().FullName);
            }

            

            //if total fragements count and fragments received from bar matches then pick the value for MT34
            //if (DictnryFrgMentclctns[pBarId].Count == DictnryFrgMentclctns[pBarId].First().getMyFragmentCount())
            //{
            //    DictnryFrgMentclctns[pBarId] = DictnryFrgMentclctns[pBarId].OrderBy(o => o.getMyFragmentId()).ToList(); //order the fragments by its ID
            //    foreach (ZigbeeFragmentWrapper item in DictnryFrgMentclctns[pBarId])
            //    {
            //        if (totalBytes == null)
            //        {
            //            SeqN = item.getSeqN();
            //            totalBytes = item.getMyGIPFragment();
            //        }                        
            //        else
            //        {
            //            totalBytes = totalBytes.Concat(item.getMyGIPFragment()).ToArray();
            //        }


            //        //SMR - 23 feb 2025
            //        //if the sequence of fragments not matching or any fragment is missing - then clear the fragment and return null
            //        if (item.getMyFragmentId() != counter)
            //        {
            //            totalBytes = null;
            //            ClearBarFragmentCollection(pBarId);
            //            break;
            //        } 
            //        counter++;
            //    }
            //}
            return totalBytes;
        }

        /// <summary>
        /// SMR - 03/11/2025
        /// The AddBarFragmentCollection method adds a new Zigbee fragment (embdGip) to the corresponding FragmentCollection identified by barId. If the barId does not exist in the dictionary (DictnryFrgMentclctns), it initializes a new FragmentCollection.
        /// Functionality: 
        /// 1. Retrieve or Create a FragmentCollection: 
        ///     Uses GetOrAdd() to check if a FragmentCollection already exists for barId. 
        ///     If it does not exist, a new FragmentCollection is created and added.
        /// 2. Add the Fragment to the Collection: 
        ///     Calls AddFragment() to insert embdGip into the fragment collection, using getSeqN() as the sequence key. 
        /// 3. Log the Fragment Addition Asynchronously: 
        ///     Writes details about the added fragment to a file asynchronously using Helper.WriteToFileAsync().
        /// </summary>
        /// <param name="barId"></param>
        /// <param name="embdGip"></param>
        public void AddBarFragmentCollection(string barId, ZigbeeFragmentWrapper embdGip)
        {            
            try
            {
                var fragmentCollection = DictnryFrgMentclctns.GetOrAdd(barId, _ => new FragmentCollection());
                fragmentCollection.AddFragment(embdGip.getSeqN(), embdGip, barId);
                Helper.WriteToFileAsync($"{DateTime.Now}: Fragment details added to the collection for barid {barId} and details are Bar ID: {embdGip.getMyBarId()}, SeqN: {embdGip.getSeqN()}, FragmentID: {embdGip.getMyFragmentId()}, Fragment Count: {embdGip.getMyFragmentCount()}, Fragment Length: {embdGip.getMyGIPFragment().Length}", $"{appConfigParams.UDPPath}{barId}.txt").ConfigureAwait(false);
            }            
            catch(Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error -AddBarFragmentCollection", ex.GetType().FullName);
            }
        }

        //public void AddBarFragmentCollection_old(string barId, ZigbeeFragmentWrapper embdGip)
        //{
        //    if (DictnryFrgMentclctns.ContainsKey(barId))
        //    {
        //        if (DictnryFrgMentclctns[barId] == null)
        //        {
        //            DictnryFrgMentclctns[barId] = new List<ZigbeeFragmentWrapper> { embdGip };
        //        }
        //        else
        //        {
        //            int totalFrgment = embdGip.getMyFragmentCount(); //get the total fragment count

        //            DictnryFrgMentclctns[barId] = DictnryFrgMentclctns[barId].OrderBy(o => o.getMyFragmentId()).ToList(); //order the fragments by its ID

        //            if(!DictnryFrgMentclctns[barId].Any(a => a.getMyFragmentId() == embdGip.getMyFragmentId())) //if fragmentID is already present then dont add to the collection again
        //                DictnryFrgMentclctns[barId].Add(embdGip);
        //        }
        //    }
        //    else
        //    {
        //        DictnryFrgMentclctns.TryAdd(barId, _ = new List<ZigbeeFragmentWrapper> { embdGip});
        //    }
        //}

        //public void ClearBarFragmentCollection(string pBarId)
        //{
        //    if (DictnryFrgMentclctns.ContainsKey(pBarId))
        //        DictnryFrgMentclctns[pBarId] = new ConcurrentDictionary<int, List<ZigbeeFragmentWrapper>>();
        //}

        /// <summary>
        /// SMR - 03/11/2025
        /// The ClearBarFragmentPerSeqN method removes a specific sequence number (pSeqN) from a bar fragment collection and, if no fragments remain for that bar ID (pBarId), it removes the entire entry from DictnryFrgMentclctns.
        /// Functionality:
        /// 1. Retrieve Fragment Collection:
        ///     Checks if the dictionary(DictnryFrgMentclctns) contains an entry for the given pBarId.
        ///     If found, retrieves the corresponding FragmentCollection.
        /// 2. Remove Specific Sequence Number(pSeqN):
        ///     Calls RemoveFragmentCollection(pSeqN) on fragmentCollection to remove the fragments associated with the given sequence number.
        /// 3. Clean Up Empty Collections:
        ///     If the fragmentCollection is now empty (IsEmpty() returns true), it removes the entire pBarId entry from DictnryFrgMentclctns.
        /// </summary>
        /// <param name="pSeqN"></param>
        /// <param name="pBarId"></param>
        public void ClearBarFragmentPerSeqN(int pSeqN, string pBarId)
        {   
            try
            {
                if (DictnryFrgMentclctns.TryGetValue(pBarId, out FragmentCollection fragmentCollection))
                {
                    fragmentCollection.RemoveFragmentCollection(pSeqN);

                    if (fragmentCollection.IsEmpty())
                        DictnryFrgMentclctns.TryRemove(pBarId, out _);
                }
            }            
            catch(Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error -ClearBarFragmentPerSeqN", ex.GetType().FullName);
            }
        }
    }

    /// <summary>
    /// SMR - 03/11/2025
    /// The FragmentCollection class manages a thread-safe collection of ZigbeeFragmentWrapper objects, grouped by an integer key. It uses a ConcurrentDictionary<int, List<ZigbeeFragmentWrapper>> to store and retrieve fragments efficiently in a multi-threaded environment. Encapsulating the nested ConcurrentDictionary.
    /// Key Features:
    /// 1. Thread-Safe Storage:
    ///     Uses ConcurrentDictionary<int, List<ZigbeeFragmentWrapper>> to handle concurrent access.
    ///     Ensures safe modifications with locking while updating fragment lists.
    /// 2. Adding Fragments (AddFragment)
    ///     If the key does not exist, a new list is created and added.
    ///     If the key exists, the fragment is added only if it does not already exist in the list.
    ///     Writes fragment details asynchronously to a log file.
    /// 3. Retrieving Fragments:
    ///     GetAllFragments() – Returns a dictionary copy of all stored fragments.
    ///     GetFragmentsByKey(int key) – Retrieves the list of fragments for a given key, returning an empty list if the key is not found.
    /// 4. Removing Fragments (RemoveFragmentCollection)
    ///     Deletes the collection of fragments associated with a specific key.
    /// 5. Checking if Collection is Empty (IsEmpty)
    ///     Returns true if no fragments exist in the collection.
    /// </summary>
    class FragmentCollection
    {
        private readonly ConcurrentDictionary<int, List<ZigbeeFragmentWrapper>> _fragments = new();

        public void AddFragment(int key, ZigbeeFragmentWrapper fragment, string barId)
        {
            try
            {
                _fragments.AddOrUpdate(
                key,
                _ => new List<ZigbeeFragmentWrapper> { fragment }, // If key does not exist, create a new list
                    (_, existingList) =>
                    {
                        lock (existingList) // Ensure thread safety when modifying the list
                        {
                            if (!existingList.Any(a => a.getMyFragmentId() == fragment.getMyFragmentId()))
                                existingList.Add(fragment);
                        }
                        return existingList;
                    }
                );

                //Helper.WriteToFileAsync($"{DateTime.Now}: Fragment details added to the collection for SeqN {key} of bar id {barId} details are {fragment.getData()}", $"{appConfigParams.UDPPath}{barId}.txt").ConfigureAwait(false);
            }          
            catch(Exception ex)
            {
                S5NTPErrorPublisher ErrorPublish = new(CommQueueManager.getBarConfig());
                DataSet dstDB = new();
                dstDB = ErrorPublish.ErrorPublish(ex, "Internal Server Error -AddFragment - FragmentCollection", ex.GetType().FullName);
            }
        }

        public Dictionary<int, List<ZigbeeFragmentWrapper>> GetAllFragments() => _fragments.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

        public List<ZigbeeFragmentWrapper> GetFragmentsByKey(int key) =>
        _fragments.TryGetValue(key, out var fragments) ? fragments : new List<ZigbeeFragmentWrapper>();

        public bool RemoveFragmentCollection(int key)
        {
            return _fragments.TryRemove(key, out _);
        }
        public bool IsEmpty() => !_fragments.Any();

    }
}
