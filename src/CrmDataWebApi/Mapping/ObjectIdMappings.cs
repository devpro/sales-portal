using MongoDB.Bson;

namespace Devpro.SalesPortal.CrmDataWebApi.Mapping
{
    internal static class ObjectIdMappings
    {
        /// <summary>
        /// Convert an object id to a string.
        /// </summary>
        /// <param name="id"></param>
        /// <returns>String value of the object id, empty if the object id is empty</returns>
        public static string ToText(ObjectId id)
        {
            return id == ObjectId.Empty ? string.Empty : id.ToString();
        }

        /// <summary>
        /// Convert a string to an object id.
        /// </summary>
        /// <param name="id"></param>
        /// <returns>Object id parsed from the string, empty if the string is not a valid object id, so that MongoDB generates one on insert</returns>
        public static ObjectId ToObjectId(string id)
        {
            return ObjectId.TryParse(id, out var objectId) ? objectId : ObjectId.Empty;
        }
    }
}
